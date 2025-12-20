namespace WeatherCoreApi.Models.Entities;

public class locations
{
    public ulong location_id { get; set; }
    public string name { get; set; } = "";
    public string city { get; set; } = "";
    public string country_code { get; set; } = ""; // char(2)
    public decimal lat { get; set; }
    public decimal lon { get; set; }
    public string timezone { get; set; } = "";
    public bool is_active { get; set; }
    public DateTime created_at { get; set; }

    public ICollection<weather_forecasts> weather_forecasts { get; set; } = new List<weather_forecasts>();
    public ICollection<weather_observations> weather_observations { get; set; } = new List<weather_observations>();
}
