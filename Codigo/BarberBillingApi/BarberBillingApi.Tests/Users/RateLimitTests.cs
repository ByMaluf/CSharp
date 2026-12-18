using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace BarberBillingApi.Tests.Users;

public sealed class RateLimitTests
{
    [Fact]
    public async Task LoginAndRegistrationShareAnIpLimit()
    {
        await using var factory = new BarberApiFactory();
        using var client = factory.CreateClient();
        for (var i = 0; i < 20; i++)
        {
            using var invalid = await client.PostAsJsonAsync("/api/auth/login", new { });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        }
        using var blocked = await client.PostAsJsonAsync("/api/users", new { });
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
    }
}
