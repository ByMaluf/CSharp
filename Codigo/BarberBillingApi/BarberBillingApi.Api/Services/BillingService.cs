using BarberBillingApi.Contracts;
using BarberBillingApi.Data;
using BarberBillingApi.Domain;
using BarberBillingApi.Errors;
using FluentValidation;

namespace BarberBillingApi.Services;

public sealed class BillingService(
    IBillingRepository repository, IValidator<BillingRequest> validator, TimeProvider clock)
    : IBillingService
{
    public async Task<BillingResponse> CreateAsync(BillingRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var entity = new Billing { Id = Guid.NewGuid(), CreatedAt = now, UpdatedAt = now };
        Apply(entity, request);
        await repository.AddAsync(entity, ct);
        await repository.SaveAsync(ct);
        return BillingResponse.From(entity);
    }

    public async Task<BillingResponse> GetAsync(Guid id, CancellationToken ct) =>
        BillingResponse.From(await FindAsync(id, ct));

    public async Task<BillingResponse> UpdateAsync(Guid id, BillingRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var entity = await FindAsync(id, ct);
        Apply(entity, request);
        entity.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        await repository.SaveAsync(ct);
        return BillingResponse.From(entity);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        repository.Remove(await FindAsync(id, ct));
        await repository.SaveAsync(ct);
    }

    public async Task<PagedBillings> ListAsync(BillingFilter filter, CancellationToken ct)
    {
        CheckPeriod(filter.StartDate, filter.EndDate);
        if (filter.Page < 1 || filter.PageSize is < 1 or > 100)
            throw new BadRequestException("Page deve ser >= 1 e pageSize entre 1 e 100.");
        if (filter.Status.HasValue && !Enum.IsDefined(filter.Status.Value) ||
            filter.PaymentMethod.HasValue && !Enum.IsDefined(filter.PaymentMethod.Value))
            throw new BadRequestException("Filtro de enum inválido.");

        var direction = filter.SortDirection?.ToLowerInvariant();
        if (direction is not ("asc" or "desc"))
            throw new BadRequestException("SortDirection deve ser asc ou desc.");

        var sort = filter.SortBy?.ToLowerInvariant();
        if (sort is not ("date" or "amount" or "barbername" or "createdat"))
            throw new BadRequestException("SortBy deve ser date, amount, barberName ou createdAt.");

        // O período é filtrado no SQLite. Para este desafio pequeno, filtros
        // textuais e ordenação decimal são realizados em memória, sem perda de precisão.
        IEnumerable<Billing> items = await repository.ListAsync(filter.StartDate, filter.EndDate, ct);
        if (!string.IsNullOrWhiteSpace(filter.BarberName))
            items = items.Where(x => x.BarberName.Contains(filter.BarberName.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(filter.ClientName))
            items = items.Where(x => x.ClientName.Contains(filter.ClientName.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(filter.ServiceName))
            items = items.Where(x => x.ServiceName.Contains(filter.ServiceName.Trim(), StringComparison.OrdinalIgnoreCase));
        if (filter.Status.HasValue) items = items.Where(x => x.Status == filter.Status);
        if (filter.PaymentMethod.HasValue) items = items.Where(x => x.PaymentMethod == filter.PaymentMethod);
        var filtered = items.ToList();
        var descending = direction == "desc";

        IOrderedEnumerable<Billing> ordered = sort switch
        {
            "amount" => descending ? filtered.OrderByDescending(x => x.Amount) : filtered.OrderBy(x => x.Amount),
            "barbername" => descending ? filtered.OrderByDescending(x => x.BarberName, StringComparer.OrdinalIgnoreCase)
                                      : filtered.OrderBy(x => x.BarberName, StringComparer.OrdinalIgnoreCase),
            "createdat" => descending ? filtered.OrderByDescending(x => x.CreatedAt) : filtered.OrderBy(x => x.CreatedAt),
            _ => descending ? filtered.OrderByDescending(x => x.Date) : filtered.OrderBy(x => x.Date)
        };
        long offset = ((long)filter.Page - 1) * filter.PageSize;
        var page = offset >= filtered.Count ? Array.Empty<BillingResponse>() :
            ordered.ThenBy(x => x.Id).Skip((int)offset).Take(filter.PageSize)
                .Select(BillingResponse.From).ToArray();
        return new PagedBillings(page, filter.Page, filter.PageSize, filtered.Count,
            (int)Math.Ceiling(filtered.Count / (double)filter.PageSize), CalculateTotal(filtered));
    }

    public async Task<PeriodTotal> TotalAsync(DateOnly start, DateOnly end, CancellationToken ct)
    {
        CheckPeriod(start, end);
        return new PeriodTotal(start, end, CalculateTotal(await repository.ListAsync(start, end, ct)));
    }

    public async Task<WeeklyReport> WeekAsync(DateOnly start, CancellationToken ct)
    {
        if (start.DayOfWeek != DayOfWeek.Monday || start.DayNumber > DateOnly.MaxValue.DayNumber - 6)
            throw new BadRequestException("weekStart deve ser uma segunda-feira válida.");
        var end = start.AddDays(6);
        var items = await repository.ListAsync(start, end, ct);
        return new WeeklyReport(start, end,
            items.OrderBy(x => x.Date).ThenBy(x => x.Id).Select(BillingResponse.From).ToArray(),
            CalculateTotal(items));
    }

    // Regra compartilhada pelos totais e pelos dois relatórios.
    public static decimal CalculateTotal(IEnumerable<Billing> items) =>
        items.Where(x => x.Status == BillingStatus.Pago).Sum(x => x.Amount);

    private async Task<Billing> FindAsync(Guid id, CancellationToken ct) =>
        await repository.FindAsync(id, ct) ?? throw new NotFoundException("Faturamento não encontrado.");

    private static void CheckPeriod(DateOnly? start, DateOnly? end)
    {
        if (start.HasValue && end.HasValue && start.Value > end.Value)
            throw new BadRequestException("A data inicial não pode ser posterior à final.");
    }

    private static void Apply(Billing entity, BillingRequest request)
    {
        entity.Date = request.Date!.Value;
        entity.BarberName = request.BarberName!.Trim();
        entity.ClientName = request.ClientName!.Trim();
        entity.ServiceName = request.ServiceName!.Trim();
        entity.Amount = request.Amount!.Value;
        entity.PaymentMethod = request.PaymentMethod!.Value;
        entity.Status = request.Status!.Value;
        entity.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
    }
}
