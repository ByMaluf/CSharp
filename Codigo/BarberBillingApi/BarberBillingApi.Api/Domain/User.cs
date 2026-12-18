using System.Text.Json.Serialization;

namespace BarberBillingApi.Domain;

public sealed class User
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string NormalizedEmail { get; private set; } = "";

    [JsonIgnore]
    public string PasswordHash { get; set; } = "";

    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; private set; }

    public static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    public void UpdateProfile(string name, string email, DateTime utcNow)
    {
        Name = name.Trim();
        Email = email.Trim();
        NormalizedEmail = NormalizeEmail(email);
        UpdatedAt = utcNow;
    }
}
