using Microsoft.AspNetCore.Mvc;
using WeatherCoreApi.Services;

namespace WeatherCoreApi.Controllers;

[ApiController] // ✅ tek kez
[Route("api/weather/observations")]
public class WeatherObservationsController : ControllerBase
{
    private readonly WeatherQueryService _query;

    public WeatherObservationsController(WeatherQueryService query)
    {
        _query = query;
    }

    /// <summary>
    /// Son 3 takvim gününün observation kayıtlarını döner (bugün dahil).
    /// GET /api/weather/observations/last-3days?locationId=4
    /// </summary>
    [HttpGet("last-3days")]
    public async Task<IActionResult> GetLast3Days([FromQuery] ulong locationId, CancellationToken ct)
    {
        var data = await _query.GetLastCalendarDaysObservationsAsync(locationId, 3, ct);
        return Ok(data);
    }
}
