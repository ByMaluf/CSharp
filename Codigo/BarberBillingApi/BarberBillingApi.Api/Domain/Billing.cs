namespace BarberBillingApi.Domain;

public enum PaymentMethod { Cartao, Dinheiro, Pix, Outro }
public enum BillingStatus { Pago, Cancelado }

public sealed class Billing
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }
    public DateOnly Date { get; set; }
    public string BarberName { get; set; } = "";
    public string ClientName { get; set; } = "";
    public string ServiceName { get; set; } = "";
    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public BillingStatus Status { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
