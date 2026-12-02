using BarberBillingApi.Domain;

namespace BarberBillingApi.Contracts;

// Nullable nos campos obrigatórios permite detectar ausência, inclusive enum e decimal.
public sealed record BillingRequest(
    DateOnly? Date, string? BarberName, string? ClientName, string? ServiceName,
    decimal? Amount, PaymentMethod? PaymentMethod, BillingStatus? Status, string? Notes);

public sealed record BillingResponse(
    Guid Id, DateOnly Date, string BarberName, string ClientName, string ServiceName,
    decimal Amount, PaymentMethod PaymentMethod, BillingStatus Status, string? Notes,
    DateTime CreatedAt, DateTime UpdatedAt)
{
    public static BillingResponse From(Billing b) => new(
        b.Id, b.Date, b.BarberName, b.ClientName, b.ServiceName, b.Amount,
        b.PaymentMethod, b.Status, b.Notes, b.CreatedAt, b.UpdatedAt);
}

public sealed class BillingFilter
{
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? BarberName { get; set; }
    public string? ClientName { get; set; }
    public string? ServiceName { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public BillingStatus? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "date";
    public string SortDirection { get; set; } = "desc";
}

public sealed record PagedBillings(
    IReadOnlyList<BillingResponse> Items, int Page, int PageSize,
    int TotalItems, int TotalPages, decimal TotalPaid);

public sealed record PeriodTotal(DateOnly StartDate, DateOnly EndDate, decimal TotalPaid);
public sealed record WeeklyReport(DateOnly StartDate, DateOnly EndDate,
    IReadOnlyList<BillingResponse> Items, decimal TotalPaid);
