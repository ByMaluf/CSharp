using BarberBillingApi.Contracts;
using BarberBillingApi.Domain;
using FluentValidation;

namespace BarberBillingApi.Validation;

public sealed class BillingValidator : AbstractValidator<BillingRequest>
{
    public BillingValidator()
    {
        RuleFor(x => x.Date).NotNull().WithMessage("A data é obrigatória.");
        RuleFor(x => x.BarberName).Cascade(CascadeMode.Stop).NotEmpty()
            .WithMessage("O nome do barbeiro é obrigatório.")
            .Must(x => x!.Trim().Length is >= 2 and <= 80)
            .WithMessage("O nome do barbeiro deve ter entre 2 e 80 caracteres.");
        RuleFor(x => x.ClientName).Cascade(CascadeMode.Stop).NotEmpty()
            .WithMessage("O nome do cliente é obrigatório.")
            .Must(x => x!.Trim().Length is >= 2 and <= 120)
            .WithMessage("O nome do cliente deve ter entre 2 e 120 caracteres.");
        RuleFor(x => x.ServiceName).Cascade(CascadeMode.Stop).NotEmpty()
            .WithMessage("O nome do serviço é obrigatório.")
            .Must(x => x!.Trim().Length is >= 2 and <= 120)
            .WithMessage("O serviço deve ter entre 2 e 120 caracteres.");
        RuleFor(x => x.Amount).NotNull().WithMessage("O valor é obrigatório.")
            .GreaterThanOrEqualTo(0m).WithMessage("O valor não pode ser negativo.");
        // Decisão de implementação: valores em BRL têm até duas casas decimais.
        RuleFor(x => x.Amount).Must(x => !x.HasValue || decimal.Round(x.Value, 2) == x.Value)
            .WithMessage("Informe no máximo duas casas decimais.");
        RuleFor(x => x.Amount).Equal(0m)
            .When(x => x.Status == BillingStatus.Cancelado && x.Amount.HasValue)
            .WithMessage("Um faturamento cancelado deve ter valor zero.");
        RuleFor(x => x.PaymentMethod).NotNull().WithMessage("O pagamento é obrigatório.")
            .IsInEnum().WithMessage("Forma de pagamento inválida.");
        RuleFor(x => x.Status).NotNull().WithMessage("O status é obrigatório.")
            .IsInEnum().WithMessage("Status inválido.");
        RuleFor(x => x.Notes).MaximumLength(500)
            .WithMessage("As observações devem ter até 500 caracteres.");
    }
}
