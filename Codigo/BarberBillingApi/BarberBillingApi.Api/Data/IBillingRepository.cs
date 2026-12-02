using BarberBillingApi.Domain;

namespace BarberBillingApi.Data;

public interface IBillingRepository
{
    Task<List<Billing>> ListAsync(DateOnly? start, DateOnly? end, CancellationToken ct);
    Task<Billing?> FindAsync(Guid id, CancellationToken ct);
    Task AddAsync(Billing billing, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
    void Remove(Billing billing);
}
