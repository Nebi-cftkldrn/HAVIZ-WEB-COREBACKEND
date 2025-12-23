using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WeatherCoreApi.Data;

namespace WeatherCoreApi.Controllers;

/// <summary>
/// View'lardan veri okuma endpoint'leri
/// Proje gereksinimleri: En az 5 view kullanımı (10 puan)
/// </summary>
[ApiController]
[Route("api/views")]
public class ViewsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _cfg;

    public ViewsController(AppDbContext db, IConfiguration cfg)
    {
        _db = db;
        _cfg = cfg;
    }

    private ulong DefaultLocationId =>
        ulong.TryParse(_cfg["DefaultLocationId"], out var id) ? id : 1;

    /// <summary>
    /// VIEW 1: vw_current_weather
    /// Her lokasyon için en güncel hava durumu gözlemi
    /// </summary>
    [HttpGet("current-weather")]
    public async Task<IActionResult> GetCurrentWeather([FromQuery] ulong? locationId, CancellationToken ct)
    {
        var locId = locationId ?? DefaultLocationId;

        var data = await _db.vw_current_weather
            .AsNoTracking()
            .Where(x => x.location_id == locId)
            .ToListAsync(ct);

        return Ok(new { location_id = locId, data });
    }

    /// <summary>
    /// VIEW 2: vw_today_hourly_forecast
    /// Bugünün saatlik tahminleri
    /// </summary>
    [HttpGet("today-forecast")]
    public async Task<IActionResult> GetTodayForecast([FromQuery] ulong? locationId, CancellationToken ct)
    {
        var locId = locationId ?? DefaultLocationId;

        var data = await _db.vw_today_hourly_forecast
            .AsNoTracking()
            .Where(x => x.location_id == locId)
            .OrderBy(x => x.forecast_for)
            .ToListAsync(ct);

        return Ok(new { location_id = locId, count = data.Count, data });
    }

    /// <summary>
    /// VIEW 3: vw_next_3days_forecast
    /// Önümüzdeki 3 günlük tahminler
    /// </summary>
    [HttpGet("next-3days")]
    public async Task<IActionResult> GetNext3DaysForecast([FromQuery] ulong? locationId, CancellationToken ct)
    {
        var locId = locationId ?? DefaultLocationId;

        var data = await _db.vw_next_3days_forecast
            .AsNoTracking()
            .Where(x => x.location_id == locId)
            .OrderBy(x => x.forecast_for)
            .ToListAsync(ct);

        return Ok(new { location_id = locId, count = data.Count, data });
    }

    /// <summary>
    /// VIEW 4: vw_observations_last_7days
    /// Son 7 günün gözlem verileri
    /// </summary>
    [HttpGet("observations-last-7days")]
    public async Task<IActionResult> GetObservationsLast7Days([FromQuery] ulong? locationId, CancellationToken ct)
    {
        var locId = locationId ?? DefaultLocationId;

        var data = await _db.vw_observations_last_7days
            .AsNoTracking()
            .Where(x => x.location_id == locId)
            .OrderBy(x => x.observed_at)
            .ToListAsync(ct);

        return Ok(new { location_id = locId, count = data.Count, data });
    }

    /// <summary>
    /// VIEW 5: vw_api_usage_daily
    /// Günlük API kullanım istatistikleri
    /// </summary>
    [HttpGet("api-usage-daily")]
    public async Task<IActionResult> GetApiUsageDaily(CancellationToken ct, [FromQuery] int days = 7)
    {
        var cutoffDate = DateTime.Now.Date.AddDays(-days);

        var data = await _db.vw_api_usage_daily
            .AsNoTracking()
            .Where(x => x.usage_date >= cutoffDate)
            .OrderByDescending(x => x.usage_date)
            .ThenByDescending(x => x.request_count)
            .ToListAsync(ct);

        return Ok(new { days, count = data.Count, data });
    }

    /// <summary>
    /// VIEW 6 (BONUS): vw_users_masked
    /// Kullanıcılar (email maskelenmiş - privacy)
    /// </summary>
    [HttpGet("users-masked")]
    public async Task<IActionResult> GetUsersMasked(CancellationToken ct)
    {
        var data = await _db.vw_users_masked
            .AsNoTracking()
            .OrderByDescending(x => x.created_at)
            .ToListAsync(ct);

        return Ok(new { count = data.Count, data });
    }

    /// <summary>
    /// VIEW 7 (BONUS): vw_api_log_masked
    /// API logları (IP maskelenmiş - privacy)
    /// </summary>
    [HttpGet("api-log-masked")]
    public async Task<IActionResult> GetApiLogMasked(CancellationToken ct, [FromQuery] int limit = 100)
    {
        var data = await _db.vw_api_log_masked
            .AsNoTracking()
            .OrderByDescending(x => x.request_ts)
            .Take(limit)
            .ToListAsync(ct);

        return Ok(new { limit, count = data.Count, data });
    }
}
