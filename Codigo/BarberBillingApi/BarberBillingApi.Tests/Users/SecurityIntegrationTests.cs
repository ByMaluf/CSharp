using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BarberBillingApi.Contracts;
using BarberBillingApi.Data;
using BarberBillingApi.Domain;
using BarberBillingApi.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;
using static BarberBillingApi.Tests.Users.UserTestClient;

namespace BarberBillingApi.Tests.Users;

public sealed class SecurityIntegrationTests(BarberApiFactory factory) : IClassFixture<BarberApiFactory>
{
    [Fact]
    public async Task InvalidInputAndMassAssignmentAreRejected()
    {
        using var client = factory.CreateClient();
        var invalid = new { name = "A", email = "invalido", password = "curta" };
        var result = await client.PostAsJsonAsync(UsersUrl, invalid);
        Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
        var problems = await result.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(3, problems.GetProperty("errors").EnumerateObject().Count());
        Assert.DoesNotContain(invalid.password, problems.ToString());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Login, new { })).StatusCode);

        const string email = "perfil@example.org";
        var elevated = new { name = "Ana", email, password = Password, role = "admin" };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(UsersUrl, elevated)).StatusCode);
        var id = await CreateAccount(client, email);
        var update = new { name = "Ana", email, id, passwordHash = "indevido" };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync(UsersUrl, update)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PutAsJsonAsync(UsersUrl, new { name = " ", email })).StatusCode);
    }

    [Fact]
    public async Task UnknownEmailAndWrongPasswordReturnSameUnauthorizedMessage()
    {
        using var client = factory.CreateClient();
        await CreateAccount(client, "existente@example.org");
        client.DefaultRequestHeaders.Authorization = null;
        foreach (var email in new[] { "existente@example.org", "ausente@example.org" })
        {
            var response = await client.PostAsJsonAsync(Login, new { email, password = "senha incorreta" });
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("E-mail ou senha inválidos.", problem.GetProperty("title").GetString());
            Assert.False(problem.TryGetProperty("accessToken", out _));
        }
    }

    [Fact]
    public async Task RejectsInvalidSignatureAndExpiration()
    {
        using var client = factory.CreateClient();
        var id = await CreateAccount(client, "validade@example.org");
        var key = factory.Services.GetRequiredService<SymmetricSecurityKey>();
        var expired = new JwtTokens(key, new PastClock()).Issue(id);
        var otherSigner = new JwtTokens(JwtTokens.ReadKey(null, true), TimeProvider.System).Issue(id);

        foreach (var token in new[] { "invalido", expired.AccessToken, otherSigner.AccessToken })
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(UsersUrl)).StatusCode);
        }
    }

    [Fact]
    public async Task BillingsRemainIsolatedAcrossAccountsAndAfterDeletion()
    {
        using var owner = factory.CreateClient();
        using var other = factory.CreateClient();
        var ownerId = await CreateAccount(owner, "owner@example.org");
        await CreateAccount(other, "other@example.org");
        var sale = new
        {
            date = "2024-03-04", barberName = "João", clientName = "Cliente",
            serviceName = "Corte", amount = 50, paymentMethod = "Pix", status = "Pago"
        };
        var post = await owner.PostAsJsonAsync("/api/billings", sale);
        Assert.Equal(HttpStatusCode.Created, post.StatusCode);
        var location = post.Headers.Location!;
        var data = await post.Content.ReadFromJsonAsync<JsonElement>();
        var billingId = data.GetProperty("id").GetGuid();
        const string total = "/api/billings/total?startDate=2024-03-04&endDate=2024-03-10";
        Assert.Equal(50m, (await owner.GetFromJsonAsync<PeriodTotal>(total))!.TotalPaid);
        Assert.Equal(0m, (await other.GetFromJsonAsync<PeriodTotal>(total))!.TotalPaid);
        Assert.Empty((await other.GetFromJsonAsync<JsonElement>("/api/billings")).GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(location)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PutAsJsonAsync(location, sale)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync(location)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync(location)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"{UsersUrl}/{ownerId}")).StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
        Assert.Null((await db.Billings.SingleAsync(b => b.Id == billingId)).OwnerId);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(location)).StatusCode);
    }

    [Fact]
    public async Task SwaggerDistinguishesPublicAndProtectedOperations()
    {
        using var client = factory.CreateClient();
        var document = await client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        var paths = document.GetProperty("paths");
        Assert.False(paths.GetProperty(UsersUrl).GetProperty("post").TryGetProperty("security", out _));
        Assert.False(paths.GetProperty(Login).GetProperty("post").TryGetProperty("security", out _));
        foreach (var url in new[] { UsersUrl, UsersUrl + "/{id}", "/api/billings", "/api/reports/pdf", "/api/reports/excel" })
        {
            var get = paths.GetProperty(url).GetProperty("get");
            Assert.True(get.GetProperty("security")[0].TryGetProperty("Bearer", out _));
            Assert.True(get.GetProperty("responses").TryGetProperty("401", out _));
        }
        Assert.DoesNotContain("passwordHash", document.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SqliteGuaranteesEmailUniquenessEvenWhenBypassingTheService()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
        foreach (var email in new[] { "indice@example.org", " INDICE@example.org " })
        {
            var user = new User { CreatedAt = DateTime.UtcNow };
            user.UpdateProfile("Ana", email, user.CreatedAt);
            factory.Services.GetRequiredService<Passwords>().Set(user, Password);
            db.Users.Add(user);
        }
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(2067, Assert.IsType<Microsoft.Data.Sqlite.SqliteException>(error.InnerException).SqliteExtendedErrorCode);
    }

    private sealed class PastClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow.AddHours(-1);
    }
}
