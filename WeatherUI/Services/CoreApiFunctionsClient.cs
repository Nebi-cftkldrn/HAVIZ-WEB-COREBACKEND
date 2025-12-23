using System.Net.Http.Json;
using System.Text.Json;

namespace WeatherUI.Services;

/// <summary>
/// Core API Functions endpoint'leri için client
/// </summary>
public class CoreApiFunctionsClient
{
    private readonly HttpClient _http;

    public CoreApiFunctionsClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<FeelsLikeResponseDto> CalculateFeelsLikeAsync(
        decimal temp,
        int humidity,
        decimal wind,
        CancellationToken ct = default)
    {
        var url = $"/api/functions/feels-like?temp={temp}&humidity={humidity}&wind={wind}";
        return await _http.GetFromJsonAsync<FeelsLikeResponseDto>(url, ct)
            ?? new FeelsLikeResponseDto();
    }

    public async Task<WindDirectionResponseDto> GetWindDirectionAsync(
        int deg,
        CancellationToken ct = default)
    {
        var url = $"/api/functions/wind-direction?deg={deg}";
        return await _http.GetFromJsonAsync<WindDirectionResponseDto>(url, ct)
            ?? new WindDirectionResponseDto();
    }

    public async Task<WeatherCalculationsResponseDto> GetWeatherWithCalculationsAsync(
        WeatherInputDto input,
        CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync("/api/functions/weather-with-calculations", input, ct);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<WeatherCalculationsResponseDto>(ct)
            ?? new WeatherCalculationsResponseDto();
    }

    // DTO'lar
    public record FeelsLikeResponseDto(
        string function,
        FeelsLikeInputDto inputs,
        FeelsLikeResultDto result
    )
    {
        public FeelsLikeResponseDto() : this("", new FeelsLikeInputDto(), new FeelsLikeResultDto()) { }
    }

    public record FeelsLikeInputDto(
        decimal temperature_c = 0,
        int humidity_pct = 0,
        decimal wind_speed_kmh = 0
    );

    public record FeelsLikeResultDto(
        decimal? feels_like_c = null,
        string formula = ""
    );

    public record WindDirectionResponseDto(
        string function,
        WindDirInputDto inputs,
        WindDirResultDto result
    )
    {
        public WindDirectionResponseDto() : this("", new WindDirInputDto(), new WindDirResultDto()) { }
    }

    public record WindDirInputDto(int wind_dir_deg = 0);
    public record WindDirResultDto(string? wind_dir_text = null);

    public record WeatherInputDto(
        decimal? temperature_c,
        int? humidity_pct,
        decimal? wind_speed_kmh,
        int? wind_dir_deg
    );

    public record WeatherCalculationsResponseDto(
        string[] functions_used,
        WeatherInputDto inputs,
        WeatherResultDto results
    )
    {
        public WeatherCalculationsResponseDto() : this(
            Array.Empty<string>(),
            new WeatherInputDto(null, null, null, null),
            new WeatherResultDto()
        )
        { }
    }

    public record WeatherResultDto(
        decimal? temperature_c = null,
        int? humidity_pct = null,
        decimal? wind_speed_kmh = null,
        int? wind_dir_deg = null,
        decimal? feels_like_c = null,
        string? wind_dir_text = null
    );
}
