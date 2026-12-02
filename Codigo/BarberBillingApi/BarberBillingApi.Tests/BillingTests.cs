using BarberBillingApi.Contracts;
using BarberBillingApi.Data;
using BarberBillingApi.Domain;
using BarberBillingApi.Errors;
using BarberBillingApi.Services;
using BarberBillingApi.Validation;
using FluentValidation;
using Xunit;

namespace BarberBillingApi.Tests;

public sealed class BillingTests
{
    private static BillingRequest Valid() => new(
        new DateOnly(2024, 3, 4), "João", "Cliente", "Corte", 250m,
        PaymentMethod.Pix, BillingStatus.Pago, null);

    [Fact]
    public void ValidBilling_IsAccepted() => Assert.True(new BillingValidator().Validate(Valid()).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("A")]
    public void InvalidBarberName_IsRejected(string name) =>
        Assert.False(new BillingValidator().Validate(Valid() with { BarberName = name }).IsValid);

    [Fact]
    public void RequiredFields_AreRejectedWhenMissing() =>
        Assert.False(new BillingValidator().Validate(new BillingRequest(null, null, null, null,
            null, null, null, null)).IsValid);

    [Fact]
    public void NegativeAmount_IsRejected() =>
        Assert.False(new BillingValidator().Validate(Valid() with { Amount = -1m }).IsValid);

    [Fact]
    public void CancelledBilling_MustHaveZeroAmount()
    {
        var validator = new BillingValidator();
        Assert.False(validator.Validate(Valid() with { Status = BillingStatus.Cancelado }).IsValid);
        Assert.True(validator.Validate(Valid() with { Status = BillingStatus.Cancelado, Amount = 0m }).IsValid);
    }

    [Fact]
    public void InvalidEnumAndLongNotes_AreRejected()
    {
        var validator = new BillingValidator();
        Assert.False(validator.Validate(Valid() with { PaymentMethod = (PaymentMethod)99 }).IsValid);
        Assert.False(validator.Validate(Valid() with { Notes = new string('x', 501) }).IsValid);
    }

    [Fact]
    public void Total_UsesOnlyPaidBillings()
    {
        var items = new[]
        {
            new Billing { Status = BillingStatus.Pago, Amount = 250m },
            new Billing { Status = BillingStatus.Pago, Amount = 100m },
            new Billing { Status = BillingStatus.Pago, Amount = 320m },
            // Registro inválido legado: mesmo assim não pode somar.
            new Billing { Status = BillingStatus.Cancelado, Amount = 999m }
        };
        Assert.Equal(670m, BillingService.CalculateTotal(items));
        Assert.Equal(0m, BillingService.CalculateTotal(Array.Empty<Billing>()));
    }

    [Fact]
    public async Task Crud_PreservesIdentityAndCreatedAt()
    {
        var service = Service(new FakeRepository());
        var created = await service.CreateAsync(Valid(), default);
        Assert.NotEqual(Guid.Empty, created.Id);
        var updated = await service.UpdateAsync(created.Id, Valid() with { Amount = 350m }, default);
        Assert.Equal(created.Id, updated.Id);
        Assert.Equal(created.CreatedAt, updated.CreatedAt);
        Assert.Equal(350m, (await service.GetAsync(created.Id, default)).Amount);
        await service.DeleteAsync(created.Id, default);
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(created.Id, default));
    }

    [Fact]
    public async Task WeeklyReport_FiltersDatesAndCalculatesTotal()
    {
        var service = Service(new FakeRepository());
        await service.CreateAsync(Valid(), default);
        await service.CreateAsync(Valid() with { Amount = 100m }, default);
        await service.CreateAsync(Valid() with { Date = new DateOnly(2024, 3, 5), Amount = 320m }, default);
        await service.CreateAsync(Valid() with { Date = new DateOnly(2024, 3, 10),
            Status = BillingStatus.Cancelado, Amount = 0m }, default);
        await service.CreateAsync(Valid() with { Date = new DateOnly(2024, 3, 11), Amount = 500m }, default);
        var data = await service.WeekAsync(new DateOnly(2024, 3, 4), default);
        Assert.Equal(new DateOnly(2024, 3, 10), data.EndDate);
        Assert.Equal(4, data.Items.Count);
        Assert.Equal(670m, data.TotalPaid);
        await Assert.ThrowsAsync<BadRequestException>(() => service.WeekAsync(new DateOnly(2024, 3, 5), default));
    }

    [Fact]
    public async Task Pagination_TotalIsCalculatedBeforePage()
    {
        var service = Service(new FakeRepository());
        await service.CreateAsync(Valid() with { Amount = 200m }, default);
        await service.CreateAsync(Valid() with { Amount = 100m }, default);
        var result = await service.ListAsync(new BillingFilter { PageSize = 1,
            SortBy = "amount", SortDirection = "asc" }, default);
        Assert.Single(result.Items);
        Assert.Equal(100m, result.Items[0].Amount);
        Assert.Equal(2, result.TotalItems);
        Assert.Equal(2, result.TotalPages);
        Assert.Equal(300m, result.TotalPaid);
    }

    [Fact]
    public async Task InvalidPeriodAndInvalidRequest_AreRejected()
    {
        var service = Service(new FakeRepository());
        await Assert.ThrowsAsync<BadRequestException>(() => service.TotalAsync(
            new DateOnly(2024, 3, 10), new DateOnly(2024, 3, 4), default));
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(Valid() with { Amount = -1m }, default));
    }

    private static BillingService Service(FakeRepository repo) =>
        new(repo, new BillingValidator(), TimeProvider.System);

    private sealed class FakeRepository : IBillingRepository
    {
        private readonly List<Billing> items = [];
        public Task<List<Billing>> ListAsync(DateOnly? start, DateOnly? end, CancellationToken ct) =>
            Task.FromResult(items.Where(x => (!start.HasValue || x.Date >= start.Value)
                && (!end.HasValue || x.Date <= end.Value)).ToList());
        public Task<Billing?> FindAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(items.FirstOrDefault(x => x.Id == id));
        public Task AddAsync(Billing billing, CancellationToken ct) { items.Add(billing); return Task.CompletedTask; }
        public Task SaveAsync(CancellationToken ct) => Task.CompletedTask;
        public void Remove(Billing billing) => items.Remove(billing);
    }
}
