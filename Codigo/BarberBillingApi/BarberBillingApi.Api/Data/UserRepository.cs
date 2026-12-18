using BarberBillingApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace BarberBillingApi.Data;

public interface IUserRepository
{
    Task<User?> FindAsync(Guid id, CancellationToken ct);
    Task<User?> ByEmailAsync(string normalizedEmail, CancellationToken ct);
    Task<bool> EmailTakenAsync(string normalizedEmail, Guid exceptId, CancellationToken ct);
    void Add(User user);
    void Remove(User user);
    Task SaveAsync(CancellationToken ct);
}

public sealed class UserRepository(BillingDbContext db) : IUserRepository
{
    public Task<User?> FindAsync(Guid id, CancellationToken ct) =>
        db.Users.SingleOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> ByEmailAsync(string normalizedEmail, CancellationToken ct) =>
        db.Users.SingleOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, ct);

    public Task<bool> EmailTakenAsync(string normalizedEmail, Guid exceptId, CancellationToken ct) =>
        db.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail && u.Id != exceptId, ct);

    public void Add(User user) => db.Users.Add(user);
    public void Remove(User user) => db.Users.Remove(user);
    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
