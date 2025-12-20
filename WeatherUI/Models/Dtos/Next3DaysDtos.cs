namespace WeatherUI.Models;

/// <summary>
/// Core API'den gelen 3 günlük tahmin response modelidir (WebUI tarafı).
/// Property isimlerini Core API ile aynı tuttuk.
/// </summary>
public sealed class Next3DaysResponseDto
{
    public ulong location_id { get; set; }
    public DateTime generated_at { get; set; }
    public List<DayForecastDto> days { get; set; } = new();
}

public sealed class DayForecastDto
{
    public DateTime date { get; set; }
    public decimal? min_temp_c { get; set; }
    public decimal? max_temp_c { get; set; }
    public List<ForecastPointDto> points { get; set; } = new();
}

public sealed class ForecastPointDto
{
    public DateTime forecast_for { get; set; }
    public decimal? temperature_c { get; set; }
    public byte? humidity_pct { get; set; }
    public decimal? wind_speed_kmh { get; set; }
    public decimal? precip_mm { get; set; }
    public byte? cloud_cover_pct { get; set; }
}
