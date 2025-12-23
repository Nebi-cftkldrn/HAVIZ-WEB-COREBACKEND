namespace WeatherCoreApi.Dtos;

// ✅ UI grafiği için hafif DTO (gereken alanlar)
// Entity'yi direkt dönmek zorunda değilsin; DTO daha temiz ve güvenli.
public sealed class ObservationPointDto
{
    public DateTime observed_at { get; set; }
    public decimal? temperature_c { get; set; }
    public byte? humidity_pct { get; set; }
    public decimal? wind_speed_kmh { get; set; }
    public decimal? precip_mm { get; set; }
    public byte? cloud_cover_pct { get; set; }
}
