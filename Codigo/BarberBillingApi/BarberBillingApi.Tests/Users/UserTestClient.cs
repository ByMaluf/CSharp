using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BarberBillingApi.Contracts;
using Xunit;

namespace BarberBillingApi.Tests.Users;

internal static class UserTestClient
{
    internal const string Password = "Frase local de teste 42";
    internal const string UsersUrl = "/api/users";
    internal const string Login = "/api/auth/login";

    internal static async Task<UserResponse> Register(HttpClient client, string email)
    {
        var result = await client.PostAsJsonAsync(UsersUrl, new { name = "  Ana  ", email, password = Password });
        Assert.Equal(HttpStatusCode.Created, result.StatusCode);
        Assert.DoesNotContain("password", await result.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        var user = (await result.Content.ReadFromJsonAsync<UserResponse>())!;
        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal($"{UsersUrl}/{user.Id}", result.Headers.Location!.AbsolutePath);
        Assert.Equal("Ana", user.Name);
        Assert.Equal(email.Trim(), user.Email);
        Assert.Equal(DateTimeKind.Utc, user.CreatedAt!.Value.Kind);
        Assert.Equal(user.CreatedAt, user.UpdatedAt);
        return user;
    }

    internal static async Task SignIn(HttpClient client, string email)
    {
        var result = await client.PostAsJsonAsync(Login, new { email, password = Password });
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.True(result.Headers.CacheControl!.NoStore);
        var login = (await result.Content.ReadFromJsonAsync<LoginResponse>())!;
        Assert.Equal("Bearer", login.TokenType);
        Assert.True(login.ExpiresAt > DateTime.UtcNow);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(login.TokenType, login.AccessToken);
    }

    internal static async Task<Guid> CreateAccount(HttpClient client, string email)
    {
        var user = await Register(client, email);
        await SignIn(client, email);
        return user.Id;
    }
}
