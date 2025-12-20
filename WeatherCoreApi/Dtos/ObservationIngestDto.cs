namespace WeatherCoreApi.Dtos;

public class ObservationIngestDto
{
    // Location resolve için
    public decimal lat { get; set; }
    public decimal lon { get; set; }

    // Yeni location gerekiyorsa (opsiyonel)
    public string? name { get; set; }
    public string? city { get; set; }
    public string? country_code { get; set; } // "TR" gibi
    public string? timezone { get; set; }     // "Europe/Istanbul" gibi

    // Observation
    public DateTime observed_at { get; set; }

    public decimal? temperature_c { get; set; }
    public ushort? sunshine_min { get; set; }
    public decimal? shortwave_w_m2 { get; set; }
    public decimal? precip_mm { get; set; }
    public byte? humidity_pct { get; set; }
    public byte? cloud_cover_pct { get; set; }
    public decimal? wind_speed_kmh { get; set; }
    public ushort? wind_dir_deg { get; set; }
}
