using BarberBillingApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace BarberBillingApi.Data;

public sealed class BillingRepository(BillingDbContext db) : IBillingRepository
{
    public async Task<List<Billing>> ListAsync(DateOnly? start, DateOnly? end, CancellationToken ct)
    {
        var query = db.Billings.AsNoTracking();
        if (start.HasValue) query = query.Where(x => x.Date >= start.Value);
        if (end.HasValue) query = query.Where(x => x.Date <= end.Value);
        return await query.ToListAsync(ct);
    }

    // Entidade rastreada para PUT e DELETE.
    public Task<Billing?> FindAsync(Guid id, CancellationToken ct) =>
        db.Billings.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task AddAsync(Billing billing, CancellationToken ct)
    {
        await db.Billings.AddAsync(billing, ct);
    }

    public async Task SaveAsync(CancellationToken ct) =>
        await db.SaveChangesAsync(ct);

    public void Remove(Billing billing) => db.Billings.Remove(billing);
}
