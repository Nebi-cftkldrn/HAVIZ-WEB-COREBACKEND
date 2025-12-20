namespace WeatherCoreApi.Dtos
{
    // <summary>
    /// /api/weather/next-3days endpoint'inin ana response'u.
    /// </summary>
    public sealed class Next3DaysResponseDto
    {
        public ulong location_id { get; set; }

        // DB view "latest batch" seçtiği için hangi batch'ten döndüğünü göstermek için ekliyoruz.
        public DateTime generated_at { get; set; }

        public List<DayForecastDto> days { get; set; } = new();
    }
}
