using Microsoft.AspNetCore.Mvc;
using WeatherCoreApi.Dtos;
using WeatherCoreApi.Services;

namespace WeatherCoreApi.Controllers;

[ApiController]
[Route("api/weather")]
public sealed class ForecastHistoryController : ControllerBase
{
    private readonly ForecastQueryService _svc;

    public ForecastHistoryController(ForecastQueryService svc)
    {
        _svc = svc;
    }

    /// <summary>
    ///  GET /api/weather/past-forecasts?locationId=4&days=3
    /// Son N takvim gününün (bugünden önce) tahminlerini döndürür.
    /// </summary>
    [HttpGet("past-forecasts")]
    public async Task<ActionResult<List<ForecastHistoryPointDto>>> GetPastForecasts(
        [FromQuery] ulong locationId,
        [FromQuery] int days = 3,
        CancellationToken ct = default)
    {
        var list = await _svc.GetPastCalendarDaysForecastsAsync(locationId, days, ct);
        return Ok(list);
    }
}
