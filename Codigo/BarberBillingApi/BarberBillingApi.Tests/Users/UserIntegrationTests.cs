using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BarberBillingApi.Contracts;
using BarberBillingApi.Data;
using BarberBillingApi.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static BarberBillingApi.Tests.Users.UserTestClient;

namespace BarberBillingApi.Tests.Users;

public sealed class UserIntegrationTests(BarberApiFactory factory) : IClassFixture<BarberApiFactory>
{
    [Fact]
    public async Task RegisterLoginReadAndUpdateBothRoutes()
    {
        using var client = factory.CreateClient();
        var user = await Register(client, "  Ana@Example.org ");
        await SignIn(client, "ana@example.org");
        Assert.Equal(user, await client.GetFromJsonAsync<UserResponse>(UsersUrl));
        var profile = await client.GetStringAsync($"{UsersUrl}/{user.Id}");
        Assert.DoesNotContain("password", profile, StringComparison.OrdinalIgnoreCase);
        var edited = await client.PutAsJsonAsync(UsersUrl, new { name = "Ana B", email = "ANA@example.org" });
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        Assert.Equal("Ana B", (await edited.Content.ReadFromJsonAsync<UserResponse>())!.Name);

        var change = new { name = "Ana C", email = "nova@example.org" };
        var response = await client.PutAsJsonAsync($"{UsersUrl}/{user.Id}", change);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<UserResponse>())!;
        Assert.Equal(user.Id, updated.Id);
        Assert.Equal(change.name, updated.Name);
        Assert.Equal(change.email, updated.Email);
        Assert.Equal(user.CreatedAt, updated.CreatedAt);
        Assert.True(updated.UpdatedAt > updated.CreatedAt);
        Assert.Equal(updated, await client.GetFromJsonAsync<UserResponse>($"{UsersUrl}/{user.Id}"));
        await SignIn(client, change.email);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
        var stored = await db.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
        Assert.NotEqual(Password, stored.PasswordHash);
        Assert.Equal(PasswordVerificationResult.Success,
            new PasswordHasher<User>().VerifyHashedPassword(stored, stored.PasswordHash, Password));
    }

    [Fact]
    public async Task DuplicateEmailIsRejectedOnCreateAndUpdate()
    {
        using var client = factory.CreateClient();
        await Register(client, "primeiro@example.org");
        var duplicate = new { name = "Outra", email = " PRIMEIRO@EXAMPLE.ORG ", password = Password };
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(UsersUrl, duplicate)).StatusCode);

        var second = await Register(client, "segundo@example.org");
        await SignIn(client, second.Email!);
        var response = await client.PutAsJsonAsync(UsersUrl, new { duplicate.name, duplicate.email });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(second, await client.GetFromJsonAsync<UserResponse>(UsersUrl));
    }

    [Fact]
    public async Task OtherAccountHasLimitedReadAndCannotChangeOrDelete()
    {
        using var client = factory.CreateClient();
        var target = await Register(client, "titular@example.org");
        var other = await Register(client, "outra@example.org");
        await SignIn(client, other.Email!);
        var url = $"{UsersUrl}/{target.Id}";
        var visible = await client.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal(target.Id, visible.GetProperty("id").GetGuid());
        Assert.Equal(target.Name, visible.GetProperty("name").GetString());
        Assert.Equal(2, visible.EnumerateObject().Count());
        var edit = new { name = "Outro", email = "troca@example.org" };
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync(url, edit)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync(url)).StatusCode);
        await SignIn(client, target.Email!);
        Assert.Equal(target, await client.GetFromJsonAsync<UserResponse>(UsersUrl));
    }

    [Fact]
    public async Task DeleteImmediatelyInvalidatesLoginAndExistingToken()
    {
        using var client = factory.CreateClient();
        var user = await Register(client, "delete@example.org");
        await SignIn(client, user.Email!);
        var missing = $"{UsersUrl}/{Guid.NewGuid()}";
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(missing)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync(missing)).StatusCode);
        var edit = new { name = "Novo", email = user.Email };
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync(missing, edit)).StatusCode);
        var deletion = await client.DeleteAsync($"{UsersUrl}/{user.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
        Assert.Empty(await deletion.Content.ReadAsByteArrayAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(UsersUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/billings")).StatusCode);
        client.DefaultRequestHeaders.Authorization = null;
        var login = await client.PostAsJsonAsync(Login, new { user.Email, password = Password });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Theory]
    [InlineData("GET", UsersUrl)]
    [InlineData("GET", UsersUrl + "/00000000-0000-0000-0000-000000000001")]
    [InlineData("PUT", UsersUrl)]
    [InlineData("PUT", UsersUrl + "/00000000-0000-0000-0000-000000000001")]
    [InlineData("DELETE", UsersUrl + "/00000000-0000-0000-0000-000000000001")]
    [InlineData("GET", "/api/billings")]
    [InlineData("POST", "/api/billings")]
    [InlineData("GET", "/api/billings/total")]
    [InlineData("GET", "/api/reports/pdf")]
    [InlineData("GET", "/api/reports/excel")]
    public async Task ProtectedRoutesRejectMissingToken(string method, string path)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(request)).StatusCode);
    }
}
