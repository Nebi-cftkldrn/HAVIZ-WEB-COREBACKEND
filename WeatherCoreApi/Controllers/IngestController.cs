using Microsoft.AspNetCore.Mvc;
using WeatherCoreApi.Dtos;
using WeatherCoreApi.Services;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;
namespace WeatherCoreApi.Controllers;

[ApiController]
[Route("api/ingest")]
public class IngestController : ControllerBase
{
    private readonly WeatherIngestService _svc;

    public IngestController(WeatherIngestService svc)
    {
        _svc = svc;
    }

    // İstersen koruma:
    // [Authorize]  veya  [Authorize(Roles="admin")]
    [HttpPost("observations")]
    public async Task<IActionResult> UpsertObservation([FromBody] ObservationIngestDto dto, CancellationToken ct)
    {
        await _svc.UpsertObservationAsync(dto, ct);
        return Ok(new { ok = true });
    }

    [HttpPost("observations/batch")]
    public async Task<IActionResult> UpsertObservationBatch([FromBody] List<ObservationIngestDto> list, CancellationToken ct)
    {
        var n = await _svc.UpsertObservationBatchAsync(list, ct);
        return Ok(new { ok = true, insertedOrUpdated = n });
    }
}
