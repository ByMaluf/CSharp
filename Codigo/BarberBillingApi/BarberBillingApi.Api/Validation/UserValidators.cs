using System.Net.Mail;
using BarberBillingApi.Contracts;
using FluentValidation;

namespace BarberBillingApi.Validation;

internal static class UserRules
{
    public static bool ValidName(string? name) => name?.Trim().Length is >= 2 and <= 100;

    public static bool ValidEmail(string? email)
    {
        var value = email?.Trim();
        return value is { Length: > 0 and <= 254 }
            && !value.Any(char.IsWhiteSpace)
            && MailAddress.TryCreate(value, out var address)
            && address.Address == value
            && address.User.Length <= 64
            && !address.User.StartsWith('.') && !address.User.EndsWith('.')
            && !address.User.Contains("..")
            && address.Host.Contains('.') && !address.Host.EndsWith('.')
            && Uri.CheckHostName(address.Host) == UriHostNameType.Dns;
    }
}

public sealed class RegisterUserValidator : AbstractValidator<RegisterUserRequest>
{
    public RegisterUserValidator()
    {
        RuleFor(r => r.Name).Must(UserRules.ValidName).WithMessage("Use de 2 a 100 caracteres no nome.");
        RuleFor(r => r.Email).Must(UserRules.ValidEmail).WithMessage("Informe um e-mail válido.");
        RuleFor(r => r.Password).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("A senha é obrigatória.")
            .Length(8, 128).WithMessage("Use de 8 a 128 caracteres na senha.");
    }
}

public sealed class UpdateUserValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserValidator()
    {
        RuleFor(r => r.Name).Must(UserRules.ValidName).WithMessage("Use de 2 a 100 caracteres no nome.");
        RuleFor(r => r.Email).Must(UserRules.ValidEmail).WithMessage("Informe um e-mail válido.");
    }
}

public sealed class LoginValidator : AbstractValidator<LoginRequest>
{
    public LoginValidator()
    {
        RuleFor(r => r.Email).Must(UserRules.ValidEmail).WithMessage("Informe um e-mail válido.");
        RuleFor(r => r.Password).NotEmpty().MaximumLength(128);
    }
}
