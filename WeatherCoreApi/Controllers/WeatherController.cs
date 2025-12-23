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

        // ✅ İstanbul saatine göre "bugün 00:00" başlangıcı alıyoruz.
        // Böylece saat 15:00 olsa bile bugünün 00:00..23:00 aralığı grafikte kalır.
        var todayStart = GetTodayIstanbulUnspecified();          // 2025-12-22 00:00:00
        var rangeEnd = todayStart.AddDays(3);                  // 3 takvim günü: [today, today+3)

        // 1) Bu 3 günlük penceredeki tüm forecast satırları
        var baseQuery = _db.weather_forecasts
            .AsNoTracking()
            .Where(x => x.location_id == locId &&
                        x.forecast_for >= todayStart &&
                        x.forecast_for < rangeEnd);

        // 2) Her forecast_for için en güncel generated_at'i bul
        // (Batch mantığı bozulsa bile her saat için en güncel kaydı seçer)
        var latestPerTime = baseQuery
            .GroupBy(x => x.forecast_for)
            .Select(g => new
            {
                forecast_for = g.Key,
                generated_at = g.Max(r => r.generated_at)
            });

        // 3) baseQuery ile latestPerTime'ı joinleyip "her saat için latest satır"ı al
        var rows = await (
            from f in baseQuery
            join lg in latestPerTime
                on new { f.forecast_for, f.generated_at }
                equals new { lg.forecast_for, lg.generated_at }
            orderby f.forecast_for
            select f
        ).ToListAsync(ct);

        // 4) Veri yoksa boş dön
        if (rows.Count == 0)
        {
            return Ok(new Next3DaysResponseDto
            {
                location_id = locId,
                generated_at = DateTime.MinValue,
                days = new List<DayForecastDto>()
            });
        }

        // 5) Response'ta göstereceğimiz generated_at:
        // Bu penceredeki satırlar arasında en güncelü
        var gen = rows.Max(x => x.generated_at);

        // 6) Noktalara çevir
        var points = rows.Select(x => new ForecastPointDto
        {
            forecast_for = x.forecast_for,
            temperature_c = x.temperature_c,
            humidity_pct = x.humidity_pct,
            cloud_cover_pct = x.cloud_cover_pct,
            wind_speed_kmh = x.wind_speed_kmh,
            precip_mm = x.precip_mm
        }).ToList();

        // 7) Gün gün grupla (takvim günü), min/max çıkar
        // Not: burada özellikle bugün + yarın + sonraki gün => maksimum 3 gün alıyoruz
        var days = points
            .GroupBy(p => p.forecast_for.Date)
            .OrderBy(g => g.Key)
            .Take(3)
            .Select(g =>
            {
                var temps = g.Where(x => x.temperature_c.HasValue)
                             .Select(x => x.temperature_c!.Value)
                             .ToList();

                return new DayForecastDto
                {
                    date = g.Key,
                    min_temp_c = temps.Count > 0 ? temps.Min() : null,
                    max_temp_c = temps.Count > 0 ? temps.Max() : null,
                    points = g.OrderBy(p => p.forecast_for).ToList()
                };
            })
            .ToList();

        return Ok(new Next3DaysResponseDto
        {
            location_id = locId,
            generated_at = gen,
            days = days
        });
    }

    // ✅ İstanbul saatine göre "bugün 00:00" üretir.
    // DB’de forecast_for büyük ihtimalle offset’siz saklandığı için Unspecified döndürüyoruz.
    private static DateTime GetTodayIstanbulUnspecified()
    {
        TimeZoneInfo tz;
        try
        {
            // Linux/macOS
            tz = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
        }
        catch
        {
            // Windows
            tz = TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time");
        }

        var nowTr = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);

        // Bugünün 00:00'ı (İstanbul)
        var todayTr = new DateTime(nowTr.Year, nowTr.Month, nowTr.Day, 0, 0, 0);

        return DateTime.SpecifyKind(todayTr, DateTimeKind.Unspecified);
    }

}
