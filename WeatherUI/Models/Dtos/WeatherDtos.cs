namespace WeatherUI.Models.Dtos;

public class HourlyForecastDto
{
    public DateTime forecast_for { get; set; }
    public decimal? temperature_c { get; set; }
}
