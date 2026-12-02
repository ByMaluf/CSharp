using BarberBillingApi.Reports;
using BarberBillingApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BarberBillingApi.Controllers;

[ApiController]
[Route("api/reports")]
public sealed class ReportsController(IBillingService service, ReportService reports) : ControllerBase
{
    [HttpGet("pdf")]
    [ProducesResponseType(typeof(FileContentResult), 200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> Pdf([FromQuery, BindRequired] DateOnly weekStart, CancellationToken ct)
    {
        var data = await service.WeekAsync(weekStart, ct);
        return File(reports.Pdf(data), "application/pdf", $"faturamento-{weekStart:yyyy-MM-dd}.pdf");
    }

    [HttpGet("excel")]
    [ProducesResponseType(typeof(FileContentResult), 200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> Excel([FromQuery, BindRequired] DateOnly weekStart, CancellationToken ct)
    {
        var data = await service.WeekAsync(weekStart, ct);
        return File(reports.Excel(data),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"faturamento-{weekStart:yyyy-MM-dd}.xlsx");
    }
}
