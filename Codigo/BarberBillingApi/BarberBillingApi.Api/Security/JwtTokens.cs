using System.Security.Cryptography;
using BarberBillingApi.Contracts;
using BarberBillingApi.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BarberBillingApi.Security;

public sealed class JwtTokens(SymmetricSecurityKey key, TimeProvider clock)
{
    private const string Issuer = "BarberBillingApi";
    private const string Audience = "BarberBillingApi.Client";

    public static SymmetricSecurityKey ReadKey(string? configured, bool development)
    {
        if (string.IsNullOrWhiteSpace(configured) && development)
            return new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));

        Span<byte> secret = stackalloc byte[32];
        if (configured is null || !Convert.TryFromBase64String(configured, secret, out var count) || count != 32)
            throw new InvalidOperationException("Configure Jwt__Key com 32 bytes aleatórios em Base64.");

        return new SymmetricSecurityKey(secret.ToArray());
    }

    public LoginResponse Issue(Guid userId)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(30);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = userId.ToString(),
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString()
            },
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        });
        return new LoginResponse(token, expires);
    }

    public static void Configure(JwtBearerOptions options, SymmetricSecurityKey key)
    {
        options.MapInboundClaims = false;
        options.IncludeErrorDetails = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidIssuer = Issuer,
            ValidateAudience = true, ValidAudience = Audience,
            ValidateIssuerSigningKey = true, IssuerSigningKey = key,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            RequireSignedTokens = true,
            RequireExpirationTime = true, ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var services = context.HttpContext.RequestServices;
                var subject = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                if (!Guid.TryParse(subject, out var id))
                {
                    context.Fail("Identificador inválido.");
                    return;
                }

                // Um JWT ainda dentro da validade perde acesso se a conta tiver sido excluída.
                var user = await services.GetRequiredService<IUserRepository>()
                    .FindAsync(id, context.HttpContext.RequestAborted);
                if (user is null)
                    context.Fail("Conta indisponível.");
                else
                    services.GetRequiredService<CurrentUser>().Set(user);
            }
        };
    }
}
