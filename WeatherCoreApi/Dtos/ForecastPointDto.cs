namespace WeatherCoreApi.Dtos
{
    public class ForecastPointDto
    {
        public DateTime forecast_for { get; set; }

        public decimal? temperature_c { get; set; }
        public byte? humidity_pct { get; set; }
        public decimal? wind_speed_kmh { get; set; }
        public decimal? precip_mm { get; set; }
        public byte? cloud_cover_pct { get; set; }
    }
}
