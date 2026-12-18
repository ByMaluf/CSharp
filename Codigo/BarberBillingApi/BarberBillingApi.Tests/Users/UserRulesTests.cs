using BarberBillingApi.Contracts;
using BarberBillingApi.Domain;
using BarberBillingApi.Security;
using BarberBillingApi.Validation;
using Microsoft.AspNetCore.Identity;
using Xunit;

namespace BarberBillingApi.Tests.Users;

public sealed class UserRulesTests
{
    private static readonly RegisterUserRequest Valid = new("Ana", "ana@example.org", "Frase de teste 42");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ana")]
    [InlineData("ana@@example.org")]
    [InlineData("ana@example")]
    [InlineData("ana@exam ple.org")]
    [InlineData("Ana <ana@example.org>")]
    [InlineData("ana..silva@example.org")]
    public void InvalidEmailFailsForRegistrationUpdateAndLogin(string? email)
    {
        Assert.False(new RegisterUserValidator().Validate(Valid with { Email = email }).IsValid);
        Assert.False(new UpdateUserValidator().Validate(new UpdateUserRequest(Valid.Name, email)).IsValid);
        Assert.False(new LoginValidator().Validate(new LoginRequest(email, Valid.Password)).IsValid);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void NameLengthIsCheckedAfterTrim(int count, bool accepted)
    {
        var name = $"  {new string('a', count)}  ";
        Assert.Equal(accepted, new RegisterUserValidator().Validate(Valid with { Name = name }).IsValid);
        Assert.Equal(accepted, new UpdateUserValidator().Validate(new UpdateUserRequest(name, Valid.Email)).IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("          ")]
    [InlineData("1234567")]
    public void RegistrationRejectsMissingOrShortPassword(string? password) =>
        Assert.False(new RegisterUserValidator().Validate(Valid with { Password = password }).IsValid);

    [Fact]
    public void UpdateTrimsFieldsNormalizesEmailAndPreservesIdentity()
    {
        var now = DateTime.UtcNow;
        var user = new User { CreatedAt = now };
        user.UpdateProfile("  Ana  ", "  Ana+teste@Example.org ", now.AddMinutes(1));
        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal("Ana", user.Name);
        Assert.Equal("Ana+teste@Example.org", user.Email);
        Assert.Equal("ANA+TESTE@EXAMPLE.ORG", user.NormalizedEmail);
        Assert.Equal(now, user.CreatedAt);
        Assert.Equal(now.AddMinutes(1), user.UpdatedAt);
    }

    [Fact]
    public void HashHasUniqueSaltAndChecksTheEntirePassword()
    {
        var passwords = new Passwords(new PasswordHasher<User>());
        var a = new User();
        var b = new User();
        passwords.Set(a, Valid.Password!);
        passwords.Set(b, Valid.Password!);
        Assert.NotEqual(Valid.Password, a.PasswordHash);
        Assert.NotEqual(a.PasswordHash, b.PasswordHash);
        Assert.Equal(PasswordVerificationResult.Success, passwords.Verify(a, Valid.Password!));
        Assert.Equal(PasswordVerificationResult.Failed, passwords.Verify(a, Valid.Password + " "));
        Assert.Equal(PasswordVerificationResult.Failed, passwords.Verify(null, Valid.Password!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("invalida")]
    [InlineData("YWJj")]
    public void ProductionRequiresConfiguredSigningKey(string? value) =>
        Assert.Throws<InvalidOperationException>(() => JwtTokens.ReadKey(value, development: false));
}
