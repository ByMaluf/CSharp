using BarberBillingApi.Domain;
using Microsoft.AspNetCore.Identity;

namespace BarberBillingApi.Security;

public sealed class Passwords
{
    private readonly User dummy = new();
    private readonly IPasswordHasher<User> hasher;

    public Passwords(IPasswordHasher<User> hasher)
    {
        this.hasher = hasher;
        Set(dummy, Guid.NewGuid().ToString());
    }

    public void Set(User user, string password) =>
        user.PasswordHash = hasher.HashPassword(user, password);

    public PasswordVerificationResult Verify(User? user, string password)
    {
        // Executa a derivação mesmo para e-mails desconhecidos.
        var candidate = user ?? dummy;
        var result = hasher.VerifyHashedPassword(candidate, candidate.PasswordHash, password);
        return user is null ? PasswordVerificationResult.Failed : result;
    }
}
