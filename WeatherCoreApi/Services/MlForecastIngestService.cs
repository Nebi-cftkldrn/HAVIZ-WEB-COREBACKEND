using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net.Http.Json;
using WeatherCoreApi.Data;
using WeatherCoreApi.Dtos;
using WeatherCoreApi.Models.Entities;
namespace WeatherCoreApi.Services;
public sealed class MlForecastIngestService
{
    private readonly AppDbContext _db;
    private readonly IHttpClientFactory _http;
    private readonly IConfiguration _cfg;

    public MlForecastIngestService(AppDbContext db, IHttpClientFactory http, IConfiguration cfg)
    {
        _db = db;
        _http = http;
        _cfg = cfg;
    }

    public async Task<int> PullAndInsertAsync(ulong locationId, CancellationToken ct)
    {
        // 1) Django endpoint’i çağır
        var path = _cfg["MlForecast:Path"] ?? "/api/forecast/";
        var client = _http.CreateClient("ml");

        var resp = await client.GetFromJsonAsync<MlForecastResponseDto>(path, ct);
        var items = resp?.forecast ?? new List<MlForecastItemDto>();

        if (items.Count == 0) return 0;

        // 2) Bu ingest’in "paket zamanı" (generated_at)
        // UI’daki view zaten MAX(generated_at) seçiyor.
        var generatedAt = DateTime.UtcNow;

        // 3) Listeyi entity’ye çevir
        var entities = new List<weather_forecasts>(items.Count);

        foreach (var it in items)
        {
            if (string.IsNullOrWhiteSpace(it.date_time)) continue;

            // Django string -> DateTime parse
            // Not: Django "Z" göndermiyorsa local gibi algılanır.
            // Biz stabil olsun diye InvariantCulture ile parse edip Unspecified tutabiliriz.
            if (!DateTime.TryParse(it.date_time, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeLocal, out var forecastFor))
            {
                continue;
            }

            entities.Add(new weather_forecasts
            {
                location_id = locationId,
                generated_at = generatedAt,
                forecast_for = DateTime.SpecifyKind(forecastFor, DateTimeKind.Unspecified),

                temperature_c = it.temperature_c,
                precip_mm = it.precipitation_mm,
                humidity_pct = it.relative_humidity_pct is null
                    ? null
                    : (byte?)Math.Clamp((int)Math.Round(it.relative_humidity_pct.Value), 0, 100),

                wind_speed_kmh = it.wind_speed_km_h,

                // Django'da yok → şimdilik null bırak
                cloud_cover_pct = null,
                wind_dir_deg = null,
                sunshine_min = null,
                shortwave_w_m2 = null,

                created_at = DateTime.UtcNow
            });
        }

        if (entities.Count == 0) return 0;

        // 4) Insert
        await _db.weather_forecasts.AddRangeAsync(entities, ct);
        var inserted = await _db.SaveChangesAsync(ct);

        // 5) (Opsiyonel) çok şişmesin diye eski tahminleri buda (ör: 30 günden eski)
        // var cutoff = DateTime.UtcNow.AddDays(-30);
        // await _db.weather_forecasts.Where(x => x.location_id == locationId && x.generated_at < cutoff).ExecuteDeleteAsync(ct);

        return inserted;
    }
}

