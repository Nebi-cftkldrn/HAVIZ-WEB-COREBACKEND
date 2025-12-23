namespace WeatherUI.Models
{
    public sealed class ForecastHistoryPointDto
    {
        public DateTime forecast_for { get; set; }
        public DateTime generated_at { get; set; }

        public decimal? temperature_c { get; set; }
        public decimal? precip_mm { get; set; }
        public byte? humidity_pct { get; set; }
        public byte? cloud_cover_pct { get; set; }
        public decimal? wind_speed_kmh { get; set; }
        public ushort? wind_dir_deg { get; set; }
        public ushort? sunshine_min { get; set; }
        public decimal? shortwave_w_m2 { get; set; }
    }

}
