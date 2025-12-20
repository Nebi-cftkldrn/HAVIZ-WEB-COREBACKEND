using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WeatherCoreApi.Data;
using WeatherCoreApi.Dtos;

namespace WeatherCoreApi.Controllers;

[ApiController]
[Route("api/weather")]
public class WeatherController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _cfg;

    public WeatherController(AppDbContext db, IConfiguration cfg)
    {
        _db = db;
        _cfg = cfg;
    }

    /// <summary>
    /// Biz şu an tek şehir ile çalıştığımız için DefaultLocationId üzerinden filtreliyoruz.
    /// appsettings.json içine örnek:
    ///   "DefaultLocationId": "1"
    /// 
    /// Eğer config’te yoksa 1’e düşer.
    /// </summary>
    private ulong DefaultLocationId =>
        ulong.TryParse(_cfg["DefaultLocationId"], out var id) ? id : 1;

    /// <summary>
    /// GET /api/weather/today-hourly
    /// - Bugünün saatlik tahminlerini DTO olarak döndürür.
    /// - Tek şehir: DefaultLocationId ile filtreler.
    /// </summary>
    [HttpGet("today-hourly")]
    public async Task<ActionResult<List<HourlyForecastDto>>> TodayHourly(CancellationToken ct)
    {
        var locId = DefaultLocationId;

        // Bugünün aralığı: [00:00, yarın 00:00)
        var start = DateTime.Today;
        var end = start.AddDays(1);

        // Not:
        // Burada doğrudan weather_forecasts tablosunu okuyoruz.
        // Eğer ileride birden fazla generated_at batch birikecekse,
        // "latest batch" mantığına geçmek istersen bugün için de view veya filtre uygulayabiliriz.
        var list = await _db.weather_forecasts
            .AsNoTracking()
            .Where(x => x.location_id == locId &&
                        x.forecast_for >= start &&
                        x.forecast_for < end)
            .OrderBy(x => x.forecast_for)
            .Select(x => new HourlyForecastDto
            {
                location_id = x.location_id,
                forecast_for = x.forecast_for,
                temperature_c = x.temperature_c,
                humidity_pct = x.humidity_pct,
                cloud_cover_pct = x.cloud_cover_pct,
                wind_speed_kmh = x.wind_speed_kmh,
                precip_mm = x.precip_mm
            })
            .ToListAsync(ct);

        return Ok(list);
    }

    /// <summary>
    /// GET /api/weather/next-3days
    /// 
    /// - Önümüzdeki 3 günü döndürür.
    /// - "Seçenek 2": DB'deki vw_next_3days_forecast_latest VIEW'ini kullanır.
    /// 
    /// Neden view?
    /// - weather_forecasts tablosunda aynı forecast_for zamanı için farklı generated_at batch'leri olabilir.
    /// - Eski yaklaşımda (sadece tarih filtresi) eski + yeni batch karışabilir.
    /// - Bu view her location için MAX(generated_at) seçtiği için sadece "en güncel tahmin paketi" döner.
    /// 
    /// Response:
    /// - Gün gün gruplanmış
    /// - Her gün için min/max sıcaklık
    /// - Ayrıca gün içindeki forecast noktaları (points)
    /// </summary>
    [HttpGet("next-3days")]
    public async Task<ActionResult<Next3DaysResponseDto>> Next3Days(CancellationToken ct)
    {
        var locId = DefaultLocationId;

        // 1) View'dan ilgili şehrin 3 günlük tahmin satırlarını alıyoruz.
        // View zaten:
        // - "latest batch" (MAX generated_at) seçiyor
        // - NOW() -> NOW()+3 day aralığını filtreliyor
        var rows = await _db.vw_next_3days_forecast_latest
            .AsNoTracking()
            .Where(x => x.location_id == locId)
            .OrderBy(x => x.forecast_for)
            .ToListAsync(ct);

        // 2) Veri yoksa boş response dönelim (client crash olmasın)
        if (rows.Count == 0)
        {
            return Ok(new Next3DaysResponseDto
            {
                location_id = locId,
                generated_at = DateTime.MinValue, // "veri yok" işareti
                days = new List<DayForecastDto>()
            });
        }

        // 3) View "latest" olduğu için normalde tek generated_at olmalı.
        // Yine de response'a set etmek için ilk satırın generated_at değerini alıyoruz.
        var gen = rows[0].generated_at;

        // 4) View satırlarını "nokta DTO"ya çeviriyoruz (UI/Graph için ideal)
        var points = rows.Select(x => new ForecastPointDto
        {
            forecast_for = x.forecast_for,
            temperature_c = x.temperature_c,
            humidity_pct = x.humidity_pct,
            cloud_cover_pct = x.cloud_cover_pct,
            wind_speed_kmh = x.wind_speed_kmh,
            precip_mm = x.precip_mm
        }).ToList();

        // 5) Noktaları gün bazında gruplayıp (forecast_for.Date),
        // her gün için min/max sıcaklık hesaplıyoruz.
        var days = points
            .GroupBy(p => p.forecast_for.Date)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                // temperature_c null olabilir; min/max hesabında null'ları dışarı alıyoruz.
                var temps = g.Where(x => x.temperature_c.HasValue)
                             .Select(x => x.temperature_c!.Value)
                             .ToList();

                return new DayForecastDto
                {
                    date = g.Key, // gün (00:00)
                    min_temp_c = temps.Count > 0 ? temps.Min() : null,
                    max_temp_c = temps.Count > 0 ? temps.Max() : null,
                    points = g.ToList()
                };
            })
            .ToList();

        // 6) Final response DTO
        return Ok(new Next3DaysResponseDto
        {
            location_id = locId,
            generated_at = gen,
            days = days
        });
    }
}
