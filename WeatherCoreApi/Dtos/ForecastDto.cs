namespace WeatherCoreApi.Dtos
{
    public sealed class MlForecastResponseDto
    {
        public string? status { get; set; }
        public List<MlForecastItemDto>? forecast { get; set; }
    }

    public sealed class MlForecastItemDto
    {
        public string? date_time { get; set; }              // "2025-12-22T23:00:00"
        public decimal? temperature_c { get; set; }
        public decimal? precipitation_mm { get; set; }
        public decimal? wind_speed_km_h { get; set; }
        public decimal? relative_humidity_pct { get; set; }
        public decimal? pressure_hpa { get; set; }          // şimdilik DB'ye yazmayacağız
        public decimal? uv_index { get; set; }              // şimdilik DB'ye yazmayacağız
    }
}
