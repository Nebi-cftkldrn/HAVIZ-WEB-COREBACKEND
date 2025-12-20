using Microsoft.EntityFrameworkCore;
using WeatherCoreApi.Data;
using WeatherCoreApi.Dtos;
using WeatherCoreApi.Models.Entities;

namespace WeatherCoreApi.Services;

public class WeatherIngestService
{
    private readonly AppDbContext _db;

    public WeatherIngestService(AppDbContext db)
    {
        _db = db;
    }

    private static decimal Round6(decimal v) =>
        Math.Round(v, 6, MidpointRounding.AwayFromZero);

    private static string NormalizeCC(string? cc)
    {
        cc = (cc ?? "TR").Trim().ToUpperInvariant();
        return cc.Length == 2 ? cc : "TR";
    }

    private static string NormalizeTz(string? tz) =>
        string.IsNullOrWhiteSpace(tz) ? "Europe/Istanbul" : tz.Trim();

    public async Task<ulong> ResolveLocationIdAsync(ObservationIngestDto dto, CancellationToken ct)
    {
        var lat = Round6(dto.lat);
        var lon = Round6(dto.lon);

        var loc = await _db.locations
            .FirstOrDefaultAsync(x => x.lat == lat && x.lon == lon, ct);

        if (loc != null)
            return loc.location_id;

        loc = new locations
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

        // (lat,lon) UNIQUE olduğu için yarış durumunda DbUpdateException gelebilir.
        // O durumda tekrar fetch yapacağız.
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

    public async Task UpsertObservationAsync(ObservationIngestDto dto, CancellationToken ct)
    {
        var locationId = await ResolveLocationIdAsync(dto, ct);

        // UNIQUE (location_id, observed_at) mantığıyla upsert
        var existing = await _db.weather_observations
            .FirstOrDefaultAsync(x => x.location_id == locationId && x.observed_at == dto.observed_at, ct);

        if (existing == null)
        {
            var entity = new weather_observations
            {
                location_id = locationId,
                observed_at = dto.observed_at,

                temperature_c = dto.temperature_c,
                sunshine_min = dto.sunshine_min,
                shortwave_w_m2 = dto.shortwave_w_m2,
                precip_mm = dto.precip_mm,
                humidity_pct = dto.humidity_pct,
                cloud_cover_pct = dto.cloud_cover_pct,
                wind_speed_kmh = dto.wind_speed_kmh,
                wind_dir_deg = dto.wind_dir_deg,

                created_at = DateTime.UtcNow
            };

            _db.weather_observations.Add(entity);
        }
        else
        {
            existing.temperature_c = dto.temperature_c;
            existing.sunshine_min = dto.sunshine_min;
            existing.shortwave_w_m2 = dto.shortwave_w_m2;
            existing.precip_mm = dto.precip_mm;
            existing.humidity_pct = dto.humidity_pct;
            existing.cloud_cover_pct = dto.cloud_cover_pct;
            existing.wind_speed_kmh = dto.wind_speed_kmh;
            existing.wind_dir_deg = dto.wind_dir_deg;
            // created_at'ı güncelleme (istemiyorsan)
        }

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // concurrency (aynı anda insert) olursa:
            // tekrar çekip update ederek sonlandır
            var row = await _db.weather_observations
                .FirstAsync(x => x.location_id == locationId && x.observed_at == dto.observed_at, ct);

            row.temperature_c = dto.temperature_c;
            row.sunshine_min = dto.sunshine_min;
            row.shortwave_w_m2 = dto.shortwave_w_m2;
            row.precip_mm = dto.precip_mm;
            row.humidity_pct = dto.humidity_pct;
            row.cloud_cover_pct = dto.cloud_cover_pct;
            row.wind_speed_kmh = dto.wind_speed_kmh;
            row.wind_dir_deg = dto.wind_dir_deg;

            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task<int> UpsertObservationBatchAsync(IEnumerable<ObservationIngestDto> list, CancellationToken ct)
    {
        // Basit batch (çok büyük batch’lerde optimize ederiz)
        var count = 0;
        foreach (var dto in list)
        {
            await UpsertObservationAsync(dto, ct);
            count++;
        }
        return count;
    }
}
