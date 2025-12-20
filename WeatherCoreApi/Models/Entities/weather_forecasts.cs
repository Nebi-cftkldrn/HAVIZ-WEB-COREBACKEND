namespace WeatherCoreApi.Models.Entities;

public class weather_forecasts
{
    public ulong forecast_id { get; set; }
    public ulong location_id { get; set; }
    public locations location { get; set; } = null!;

    public DateTime generated_at { get; set; }
    public DateTime forecast_for { get; set; }

    public decimal? temperature_c { get; set; }
    public ushort? sunshine_min { get; set; }
    public decimal? shortwave_w_m2 { get; set; }
    public decimal? precip_mm { get; set; }
    public byte? humidity_pct { get; set; }
    public byte? cloud_cover_pct { get; set; }
    public decimal? wind_speed_kmh { get; set; }
    public ushort? wind_dir_deg { get; set; }

    public DateTime created_at { get; set; }
}
