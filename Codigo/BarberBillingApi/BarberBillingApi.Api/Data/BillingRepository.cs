using BarberBillingApi.Domain;
using BarberBillingApi.Security;
using Microsoft.EntityFrameworkCore;

namespace BarberBillingApi.Data;

public sealed class BillingRepository(BillingDbContext db, CurrentUser current) : IBillingRepository
{
    // O mesmo filtro atende a listagem, os totais, os relatórios e as operações por ID.
    private IQueryable<Billing> Owned => db.Billings.Where(x => x.OwnerId == current.Account.Id);

    public async Task<List<Billing>> ListAsync(DateOnly? start, DateOnly? end, CancellationToken ct)
    {
        var query = Owned.AsNoTracking();
        if (start.HasValue) query = query.Where(x => x.Date >= start.Value);
        if (end.HasValue) query = query.Where(x => x.Date <= end.Value);
        return await query.ToListAsync(ct);
    }

    // Entidade rastreada para PUT e DELETE.
    public Task<Billing?> FindAsync(Guid id, CancellationToken ct) =>
        Owned.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task AddAsync(Billing billing, CancellationToken ct)
    {
        billing.OwnerId = current.Account.Id;
        await db.Billings.AddAsync(billing, ct);
    }

    public async Task SaveAsync(CancellationToken ct) =>
        await db.SaveChangesAsync(ct);

    public void Remove(Billing billing) => db.Billings.Remove(billing);
}
