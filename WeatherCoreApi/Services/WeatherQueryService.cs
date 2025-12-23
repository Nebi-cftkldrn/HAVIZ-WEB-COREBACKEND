using Microsoft.EntityFrameworkCore;
using WeatherCoreApi.Data;
using WeatherCoreApi.Dtos;

namespace WeatherCoreApi.Services;

/// <summary>
/// Okuma (query) işleri burada.
/// Ingest (insert/update) ile karışmasın diye ayrı servis.
/// </summary>
public sealed class WeatherQueryService
{
    private readonly AppDbContext _db;

    public WeatherQueryService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// "Son N takvim günü" (bugün dahil) gözlemlerini getirir.
    /// Örn: Bugün 21 ise N=3 => 19, 20, 21 döner. (18 asla gelmez)
    /// </summary>
    public async Task<List<ObservationReadDto>> GetLastCalendarDaysObservationsAsync(
        ulong locationId, int days, CancellationToken ct)
    {
        if (days <= 0) days = 3;

        // İstanbul saatine göre "bugün" hesapla
        var nowTr = GetNowIstanbulUnspecified();

        // Takvim günü mantığı:
        // Bugün dahil son N gün => başlangıç: (bugün - (N-1)) 00:00
        var start = nowTr.Date.AddDays(-(days - 1));

        // Bitiş (exclusive): yarın 00:00
        var endExclusive = nowTr.Date.AddDays(1);

        return await _db.weather_observations
            .AsNoTracking()
            .Where(x => x.location_id == locationId
                        && x.observed_at >= start
                        && x.observed_at < endExclusive)
            .OrderBy(x => x.observed_at)
            .Select(x => new ObservationReadDto
            {
                location_id = x.location_id,
                observed_at = x.observed_at,

                temperature_c = x.temperature_c,
                humidity_pct = x.humidity_pct,
                wind_speed_kmh = x.wind_speed_kmh,
                precip_mm = x.precip_mm,
                cloud_cover_pct = x.cloud_cover_pct,

                sunshine_min = x.sunshine_min,
                shortwave_w_m2 = x.shortwave_w_m2,
                wind_dir_deg = x.wind_dir_deg
            })
            .ToListAsync(ct);
    }

    /// <summary>
    /// TZ helper: Windows/Linux farkını güvenli yönetir.
    /// observed_at DB'de "offsetsiz" tutulduğu için Unspecified kullanıyoruz.
    /// </summary>
    private static DateTime GetNowIstanbulUnspecified()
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
        return DateTime.SpecifyKind(nowTr, DateTimeKind.Unspecified);
    }
}
