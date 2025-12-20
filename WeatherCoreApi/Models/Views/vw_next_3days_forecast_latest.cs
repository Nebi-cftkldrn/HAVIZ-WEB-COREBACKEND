using Microsoft.EntityFrameworkCore;

namespace WeatherCoreApi.Models.Views;

/// <summary>
/// Bu sınıf bir TABLO değil, MySQL VIEW temsilidir.
/// EF Core bu tip yapılarda genelde primary key bekler.
/// View'larda key olmayabilir, bu yüzden [Keyless] kullanıyoruz.
/// 
/// Önemli:
/// - Bu entity read-only gibi düşünülmeli.
/// - INSERT/UPDATE için kullanılmaz.
/// </summary>
[Keyless]
public class vw_next_3days_forecast_latest
{
    // View, weather_forecasts tablosunun kolonlarını döndürüyor (wf.*)
    // Bu yüzden buradaki property isimlerini DB kolonlarıyla aynı yaptık.

    public ulong forecast_id { get; set; }
    public ulong location_id { get; set; }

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
