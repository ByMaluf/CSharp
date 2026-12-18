using BarberBillingApi.Contracts;
using BarberBillingApi.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace BarberBillingApi.Security;

public sealed class SwaggerSecurity : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.MethodInfo.DeclaringType == typeof(UsersController))
        {
            operation.Summary = context.MethodInfo.Name switch
            {
                nameof(UsersController.Register) => "Cadastrar uma conta e receber a URL do perfil",
                nameof(UsersController.Profile) => "Consultar o perfil autenticado",
                nameof(UsersController.GetById) => "Consultar por ID. Para outra conta, retorna apenas ID e nome",
                nameof(UsersController.UpdateProfile) => "Atualizar nome e e-mail do perfil autenticado",
                nameof(UsersController.Update) => "Atualizar a própria conta pelo ID",
                nameof(UsersController.Delete) => "Excluir a própria conta e invalidar o acesso",
                _ => operation.Summary
            };
        }
        if (context.MethodInfo.DeclaringType == typeof(AuthController))
            operation.Summary = "Entrar com e-mail e senha e receber um JWT válido por 30 minutos";

        if (context.ApiDescription.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
            return;

        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            }] = Array.Empty<string>()
        });
        operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Token ausente, inválido ou expirado" });
    }
}

public sealed class UserRequestSchema : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.Type != typeof(RegisterUserRequest) && context.Type != typeof(UpdateUserRequest)
            && context.Type != typeof(LoginRequest)) return;

        foreach (var (key, field) in schema.Properties)
        {
            schema.Required.Add(key);
            field.Nullable = false;
            if (key == "email")
            {
                field.Format = "email";
                field.Description = "E-mail único após remover espaços externos e ignorar maiúsculas.";
            }
            if (key == "name") field.Description = "De 2 a 100 caracteres após remover espaços externos.";
            if (key == "password")
            {
                field.Format = "password";
                field.WriteOnly = true;
                field.MinLength = context.Type == typeof(RegisterUserRequest) ? 8 : 1;
                field.MaxLength = 128;
            }
        }
    }
}
