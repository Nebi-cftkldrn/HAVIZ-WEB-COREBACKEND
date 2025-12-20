using System.Net.Http.Json;
using WeatherUI.Models; // DTO'lar burada olacak

namespace WeatherUI.Services;

/// <summary>
/// WebUI'nin Core API'den hava durumu verisi çektiği client.
/// DB'ye ASLA bağlanmaz.
/// </summary>
public sealed class CoreApiWeatherClient
{
    private readonly HttpClient _http;

    public CoreApiWeatherClient(HttpClient http)
    {
        _http = http;
    }

    /// <summary>
    /// Core API: GET /api/weather/next-3days
    /// 3 günlük tahmini (latest batch view üzerinden) alır.
    /// </summary>
    public async Task<Next3DaysResponseDto> GetNext3DaysAsync(CancellationToken ct = default)
    {
        // Not: endpoint "public" ise token gerekmez.
        // İleride auth istersen AuthTokenHandler ile Bearer ekleyebiliriz.
        var data = await _http.GetFromJsonAsync<Next3DaysResponseDto>("/api/weather/next-3days", cancellationToken: ct);

        return data ?? new Next3DaysResponseDto(); // null gelirse boş dön
    }
}
