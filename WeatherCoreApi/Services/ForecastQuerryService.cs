using Microsoft.EntityFrameworkCore;
using WeatherCoreApi.Data;
using WeatherCoreApi.Dtos;
using WeatherCoreApi.Models.Entities;

namespace WeatherCoreApi.Services;

public sealed class ForecastQueryService
{
    private readonly AppDbContext _db;

    public ForecastQueryService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// ✅ "Geçmiş tahminler" için:
    /// Bugünün (TR) başlamasından geriye doğru N takvim gününü döndürür.
    ///
    /// Örnek (days=3):
    /// - Bugün 22 ise -> 19,20,21 günlerinin saatlik tahminleri gelir.
    ///
    /// ⚠️ Not:
    /// DB'de aynı forecast_for için birden fazla kayıt varsa (farklı generated_at),
    /// her forecast_for için "en yeni generated_at" seçilir.
    ///
    /// Bu seçimleri LINQ-to-SQL yerine memory'de yapıyoruz ki
    /// EF Core translation bug'ına (EmptyProjectionMember) takılmayalım.
    /// </summary>
    public async Task<List<ForecastHistoryPointDto>> GetPastCalendarDaysForecastsAsync(
        ulong locationId,
        int days,
        CancellationToken ct)
    {
        if (days <= 0) days = 3;

        // ✅ Takvim günü hesabı: İstanbul saatine göre "bugün 00:00"
        var todayStart = GetIstanbulTodayStartUnspecified();

        // ✅ Geçmiş aralık: [today-days , today)
        var from = todayStart.AddDays(-days);
        var to = todayStart;

        // 1) DB'den ham veriyi çek (translate zorlamıyoruz)
        //    - Bu query basit olduğu için EF kesin çevirir.
        var rows = await _db.weather_forecasts
            .AsNoTracking()
            .Where(x =>
                x.location_id == locationId &&
                x.forecast_for >= from &&
                x.forecast_for < to)
            .ToListAsync(ct);

        if (rows.Count == 0)
            return new List<ForecastHistoryPointDto>();

        // 2) Aynı forecast_for varsa en yeni generated_at olanı seç (memory'de)
        //    - Bu sayede "gün geldiğinde eskiler DB'de dursa bile grafikte otomatik düşer"
        var latestPerHour = rows
            .GroupBy(x => x.forecast_for)
            .Select(g => g.OrderByDescending(x => x.generated_at).First())
            .OrderBy(x => x.forecast_for)
            .ToList();

        // 3) DTO map (memory'de)
        return latestPerHour.Select(x => new ForecastHistoryPointDto
        {
            forecast_for = x.forecast_for,
            generated_at = x.generated_at,

            temperature_c = x.temperature_c,
            precip_mm = x.precip_mm,
            humidity_pct = (byte?)x.humidity_pct,
            cloud_cover_pct = (byte?)x.cloud_cover_pct,
            wind_speed_kmh = x.wind_speed_kmh,
            wind_dir_deg = (ushort?)x.wind_dir_deg,
            sunshine_min = (ushort?)x.sunshine_min,
            shortwave_w_m2 = x.shortwave_w_m2
        }).ToList();
    }

    /// <summary>
    /// İstanbul saatine göre bugünün 00:00'ını DateTimeKind.Unspecified olarak döndürür.
    /// DB'deki forecast_for/observed_at alanların da genelde offset'siz olduğu için
    /// karşılaştırmalar daha tutarlı olur.
    /// </summary>
    private static DateTime GetIstanbulTodayStartUnspecified()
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

        // Bugün 00:00 (TR)
        var start = new DateTime(nowTr.Year, nowTr.Month, nowTr.Day, 0, 0, 0);

        // DB alanların offset'siz saklandığı varsayımıyla Unspecified
        return DateTime.SpecifyKind(start, DateTimeKind.Unspecified);
    }
}
