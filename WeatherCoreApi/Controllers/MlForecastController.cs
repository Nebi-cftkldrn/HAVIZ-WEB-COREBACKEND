using Microsoft.AspNetCore.Mvc;
using WeatherCoreApi.Services;

namespace WeatherCoreApi.Controllers;

[ApiController]
[Route("api/weather")]
public sealed class MlForecastController : ControllerBase
{
    private readonly MlForecastIngestService _svc;
    private readonly IConfiguration _cfg;

    public MlForecastController(MlForecastIngestService svc, IConfiguration cfg)
    {
        _svc = svc;
        _cfg = cfg;
    }

    private ulong DefaultLocationId =>
        ulong.TryParse(_cfg["DefaultLocationId"], out var id) ? id : 1;

    /// <summary>
    /// POST /api/weather/ml/pull
    /// Django ML forecast -> weather_forecasts tablosuna insert eder.
    /// </summary>
    [HttpPost("ml/pull")]
    public async Task<ActionResult> Pull(CancellationToken ct)
    {
        var locId = DefaultLocationId;
        var inserted = await _svc.PullAndInsertAsync(locId, ct);
        return Ok(new { location_id = locId, inserted });
    }
}
