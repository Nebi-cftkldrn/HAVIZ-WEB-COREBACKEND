using Microsoft.EntityFrameworkCore;
using WeatherCoreApi.Data;
using WeatherCoreApi.Dtos;

namespace WeatherCoreApi.Services;

public class WeatherIngestService
{
    private readonly AppDbContext _db;

    public WeatherIngestService(AppDbContext db)
    {
        _db = db;
    }

    // -----------------------------
    // Yardımcılar (aynı kalabilir)
    // -----------------------------
    private static decimal Round6(decimal v) =>
        Math.Round(v, 6, MidpointRounding.AwayFromZero);

    private static string NormalizeCC(string? cc)
    {
        cc = (cc ?? "TR").Trim().ToUpperInvariant();
        return cc.Length == 2 ? cc : "TR";
    }

    private static string NormalizeTz(string? tz) =>
        string.IsNullOrWhiteSpace(tz) ? "Europe/Istanbul" : tz.Trim();

    /// <summary>
    /// (lat, lon) üzerinden location_id çözer (yoksa oluşturur).
    /// Bu kısım SP ile ilgili değil, observation SP’si location_id istediği için hâlâ gerekli.
    /// </summary>
    public async Task<ulong> ResolveLocationIdAsync(ObservationIngestDto dto, CancellationToken ct)
    {
        var lat = Round6(dto.lat);
        var lon = Round6(dto.lon);

        var loc = await _db.locations
            .FirstOrDefaultAsync(x => x.lat == lat && x.lon == lon, ct);

        if (loc != null)
            return loc.location_id;

        loc = new Models.Entities.locations
        {
            lat = lat,
            lon = lon,
            name = string.IsNullOrWhiteSpace(dto.name) ? "Unknown" : dto.name.Trim(),
            city = string.IsNullOrWhiteSpace(dto.city) ? "Unknown" : dto.city.Trim(),
            country_code = NormalizeCC(dto.country_code),
            timezone = NormalizeTz(dto.timezone),
            is_active = true,
            created_at = DateTime.UtcNow
        };

        _db.locations.Add(loc);

        // (lat,lon) UNIQUE ise yarış durumunda exception olabilir → tekrar fetch
        try
        {
            await _db.SaveChangesAsync(ct);
            return loc.location_id;
        }
        catch (DbUpdateException)
        {
            var again = await _db.locations
                .FirstAsync(x => x.lat == lat && x.lon == lon, ct);

            return again.location_id;
        }
    }

    /// <summary>
    /// Observation kaydını SP ile upsert eder.
    /// - Aynı (location_id, observed_at) gelirse UPDATE olur
    /// - Yoksa INSERT olur
    ///
    /// NOT: Bunun çalışması için DB'de UNIQUE(location_id, observed_at) olmalı.
    /// </summary>
    public async Task UpsertObservationAsync(ObservationIngestDto dto, CancellationToken ct)
    {
        // 1) Location çöz
        var locationId = await ResolveLocationIdAsync(dto, ct);

        // 2) SP çağır (EF Core raw SQL)
        // ExecuteSqlInterpolatedAsync -> parametreli gider, SQL injection riski yoktur.
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
CALL sp_upsert_weather_observation(
    {locationId},
    {dto.observed_at},

    {dto.temperature_c},
    {dto.sunshine_min},
    {dto.shortwave_w_m2},
    {dto.precip_mm},
    {dto.humidity_pct},
    {dto.cloud_cover_pct},
    {dto.wind_speed_kmh},
    {dto.wind_dir_deg}
);", ct);
    }

    /// <summary>
    /// Batch upsert: çok sayıda gözlem gelirse tek tek SP çağırır.
    /// Performans için transaction içine alıyoruz (tek tek commit yapmasın diye).
    /// </summary>
    public async Task<int> UpsertObservationBatchAsync(IEnumerable<ObservationIngestDto> list, CancellationToken ct)
    {
        if (list == null) return 0;

        var count = 0;

        // Transaction: batch insert/update işlemleri daha stabil + hızlı olur
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        foreach (var dto in list)
        {
            await UpsertObservationAsync(dto, ct);
            count++;
        }

        await tx.CommitAsync(ct);
        return count;
    }
}
