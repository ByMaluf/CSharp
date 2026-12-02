using BarberBillingApi.Contracts;
using BarberBillingApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BarberBillingApi.Controllers;

[ApiController]
[Route("api/billings")]
public sealed class BillingController(IBillingService service) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(BillingResponse), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Create(BillingRequest request, CancellationToken ct)
    {
        var billing = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = billing.Id }, billing);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedBillings), 200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> List([FromQuery] BillingFilter filter, CancellationToken ct) =>
        Ok(await service.ListAsync(filter, ct));

    [HttpGet("total")]
    [ProducesResponseType(typeof(PeriodTotal), 200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> Total([FromQuery, BindRequired] DateOnly startDate,
        [FromQuery, BindRequired] DateOnly endDate, CancellationToken ct) =>
        Ok(await service.TotalAsync(startDate, endDate, ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BillingResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct) =>
        Ok(await service.GetAsync(id, ct));

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(BillingResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Update(Guid id, BillingRequest request, CancellationToken ct) =>
        Ok(await service.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
