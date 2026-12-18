using BarberBillingApi.Contracts;
using BarberBillingApi.Security;
using BarberBillingApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BarberBillingApi.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(UserService users, JwtTokens tokens) : ControllerBase
{
    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("credentials")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(LoginResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(429)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var id = await users.AuthenticateAsync(request, ct);
        if (id is null)
            return Problem(statusCode: 401, title: "E-mail ou senha inválidos.");
        return Ok(tokens.Issue(id.Value));
    }
}
