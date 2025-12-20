using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WeatherCoreApi.Data;

namespace WeatherCoreApi.Controllers;

[ApiController]
[Route("api/health")]
public class HealthController : ControllerBase
{
    private readonly AppDbContext _db;
    public HealthController(AppDbContext db) => _db = db;

    [HttpGet("db")]
    public async Task<IActionResult> Db()
    {
        var canConnect = await _db.Database.CanConnectAsync();
        return Ok(new { canConnect });
    }
    [HttpGet("counts")]
    public async Task<IActionResult> Counts()
    {
        var locations = await _db.locations.CountAsync();
        var obs = await _db.weather_observations.CountAsync();
        var fc = await _db.weather_forecasts.CountAsync();

        return Ok(new { locations, obs, fc });
    }

}
