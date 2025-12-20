using System.Net.Http.Json;
using System.Text.Json;
using WeatherUI.Models.Dtos;

namespace WeatherUI.Services;

public class CoreApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

    public CoreApiClient(HttpClient http) => _http = http;

    public async Task<List<HourlyForecastDto>> GetTodayHourlyAsync()
        => await _http.GetFromJsonAsync<List<HourlyForecastDto>>("/api/weather/today-hourly", _jsonOptions)
           ?? new List<HourlyForecastDto>();
}
