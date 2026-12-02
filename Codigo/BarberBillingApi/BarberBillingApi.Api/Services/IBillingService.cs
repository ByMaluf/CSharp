using BarberBillingApi.Contracts;

namespace BarberBillingApi.Services;

public interface IBillingService
{
    Task<BillingResponse> CreateAsync(BillingRequest request, CancellationToken ct);
    Task<BillingResponse> GetAsync(Guid id, CancellationToken ct);
    Task<PagedBillings> ListAsync(BillingFilter filter, CancellationToken ct);
    Task<BillingResponse> UpdateAsync(Guid id, BillingRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
    Task<PeriodTotal> TotalAsync(DateOnly start, DateOnly end, CancellationToken ct);
    Task<WeeklyReport> WeekAsync(DateOnly start, CancellationToken ct);
}
