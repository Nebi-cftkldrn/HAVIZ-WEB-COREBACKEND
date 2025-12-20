namespace WeatherCoreApi.Models.Entities;

public class weather_observations
{
    public ulong observation_id { get; set; }
    public ulong location_id { get; set; }
    public locations location { get; set; } = null!;

    public DateTime observed_at { get; set; }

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
