using BarberBillingApi.Contracts;
using BarberBillingApi.Data;
using BarberBillingApi.Domain;
using BarberBillingApi.Errors;
using BarberBillingApi.Security;
using FluentValidation;
using Microsoft.AspNetCore.Identity;

namespace BarberBillingApi.Services;

public sealed class UserService(
    IUserRepository users, CurrentUser current, Passwords passwords, TimeProvider clock,
    IValidator<RegisterUserRequest> registration, IValidator<UpdateUserRequest> update,
    IValidator<LoginRequest> login)
{
    public async Task<UserResponse> RegisterAsync(RegisterUserRequest request, CancellationToken ct)
    {
        await registration.ValidateAndThrowAsync(request, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var user = new User { CreatedAt = now };
        await CheckEmailAsync(request.Email!, user.Id, ct);
        user.UpdateProfile(request.Name!, request.Email!, now);
        passwords.Set(user, request.Password!);
        users.Add(user);
        await users.SaveAsync(ct);
        return UserResponse.Profile(user);
    }

    public async Task<Guid?> AuthenticateAsync(LoginRequest request, CancellationToken ct)
    {
        await login.ValidateAndThrowAsync(request, ct);
        var user = await users.ByEmailAsync(User.NormalizeEmail(request.Email!), ct);
        var result = passwords.Verify(user, request.Password!);
        if (result == PasswordVerificationResult.Failed || user is null) return null;
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            passwords.Set(user, request.Password!);
            await users.SaveAsync(ct);
        }
        return user.Id;
    }

    public UserResponse Profile() => UserResponse.Profile(current.Account);

    public async Task<UserResponse> GetAsync(Guid id, CancellationToken ct)
    {
        if (id == current.Account.Id) return Profile();
        var user = await FindAsync(id, ct);
        return new UserResponse(user.Id, user.Name);
    }

    public async Task<UserResponse> UpdateAsync(Guid? id, UpdateUserRequest request, CancellationToken ct)
    {
        var user = await RequireOwnerAsync(id ?? current.Account.Id, ct);
        await update.ValidateAndThrowAsync(request, ct);
        if (user.NormalizedEmail != User.NormalizeEmail(request.Email!))
            await CheckEmailAsync(request.Email!, user.Id, ct);

        user.UpdateProfile(request.Name!, request.Email!, clock.GetUtcNow().UtcDateTime);
        await users.SaveAsync(ct);
        return UserResponse.Profile(user);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        users.Remove(await RequireOwnerAsync(id, ct));
        await users.SaveAsync(ct);
    }

    private async Task<User> RequireOwnerAsync(Guid id, CancellationToken ct)
    {
        if (current.Account.Id == id) return current.Account;
        await FindAsync(id, ct);
        throw new ForbiddenException();
    }

    private async Task<User> FindAsync(Guid id, CancellationToken ct) =>
        await users.FindAsync(id, ct) ?? throw new NotFoundException("Usuário não encontrado.");

    private async Task CheckEmailAsync(string email, Guid id, CancellationToken ct)
    {
        if (await users.EmailTakenAsync(User.NormalizeEmail(email), id, ct))
            throw new ConflictException("E-mail já cadastrado.");
    }
}
