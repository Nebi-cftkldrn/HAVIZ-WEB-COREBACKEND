namespace WeatherCoreApi.Dtos
{
    /// <summary>
    /// Bir günün (date) içindeki tüm forecast noktalarını taşır + min/max özetini verir.
    /// </summary>
    public sealed class DayForecastDto
    {
        public DateTime date { get; set; } // örn: 2025-12-15 00:00:00

        public decimal? min_temp_c { get; set; }
        public decimal? max_temp_c { get; set; }

        public List<ForecastPointDto> points { get; set; } = new();
    }
}
