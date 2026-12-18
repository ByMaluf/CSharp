using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BarberBillingApi.Errors;

public sealed class ForbiddenException : Exception { }
public sealed class ConflictException(string message) : Exception(message) { }
public sealed class NotFoundException(string message) : Exception(message) { }
public sealed class BadRequestException(string message) : Exception(message) { }

public sealed class ApiExceptionFilter(ILogger<ApiExceptionFilter> logger) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is OperationCanceledException &&
            context.HttpContext.RequestAborted.IsCancellationRequested)
            return;

        ProblemDetails problem;
        switch (context.Exception)
        {
            case ValidationException validation:
                problem = new ValidationProblemDetails(validation.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()))
                {
                    Status = 400, Title = "Dados inválidos."
                };
                break;
            case BadRequestException bad:
                problem = new ProblemDetails { Status = 400, Title = bad.Message };
                break;
            case ForbiddenException:
                problem = new ProblemDetails { Status = 403, Title = "Somente o titular pode alterar esta conta." };
                break;
            case ConflictException conflict:
                problem = new ProblemDetails { Status = 409, Title = conflict.Message };
                break;
            case NotFoundException notFound:
                problem = new ProblemDetails { Status = 404, Title = notFound.Message };
                break;
            case DbUpdateConcurrencyException:
                problem = new ProblemDetails { Status = 409, Title = "Conflito durante a atualização. Consulte o recurso novamente." };
                break;
            case DbUpdateException dbError when dbError.InnerException is SqliteException sqlite
                && sqlite.SqliteExtendedErrorCode is 1555 or 2067:
                problem = new ProblemDetails { Status = 409, Title = "Conflito com um registro existente." };
                break;
            default:
                logger.LogError(context.Exception, "Erro inesperado no endpoint.");
                problem = new ProblemDetails { Status = 500, Title = "Não foi possível concluir a operação." };
                break;
        }
        problem.Instance = context.HttpContext.Request.Path.Value;
        context.Result = new ObjectResult(problem) { StatusCode = problem.Status };
        context.ExceptionHandled = true;
    }
}
