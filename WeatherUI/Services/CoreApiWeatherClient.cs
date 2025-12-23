using System.Text.Json;
using System.Net.Http.Json;
using WeatherUI.Models;
using WeatherUI.Models.Dtos;

namespace WeatherUI.Services;

public sealed class CoreApiWeatherClient
{
    private readonly HttpClient _http;

    public CoreApiWeatherClient(HttpClient http)
    {
        _http = http;
    }

    /// <summary>
    /// Core API: GET /api/weather/next-3days
    /// 3 günlük tahmini alır.
    /// </summary>
    public async Task<Next3DaysResponseDto> GetNext3DaysAsync(CancellationToken ct = default)
    {
        var data = await _http.GetFromJsonAsync<Next3DaysResponseDto>(
            "/api/weather/next-3days",
            cancellationToken: ct);

        return data ?? new Next3DaysResponseDto();
    }

    /// <summary>
    /// Core API: GET /api/weather/observations/last-3days?locationId=4
    /// Son 3 takvim gününün observation verilerini döner.
    /// days parametresini şimdilik sadece 3 için kullanıyoruz (endpoint adı last-3days).
    /// </summary>
    public async Task<List<ObservationDto>> GetLastDaysObservationsAsync(
        int days,
        ulong? locationId,
        CancellationToken ct = default)
    {
        // locationId null gelirse "default location" mantığına göre 4 verelim ya da 2.
        // Sen "4 mantıklı" demiştin, istersen 4 bırak.
        var locId = locationId ?? 4UL;

        // ŞU AN endpoint sabit: last-3days
        // (İstersen sonra /last?days=3 gibi genelleştiririz)
        var url = $"/api/weather/observations/last-3days?locationId={locId}";

        var resp = await _http.GetAsync(url, ct);

        // Burada 404 olursa stacktrace yerine sebebi net görmek için:
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException(
                $"Core API call failed. Status={(int)resp.StatusCode} {resp.StatusCode}. Url={url}. Body={body}");
        }

        var data = await resp.Content.ReadFromJsonAsync<List<ObservationDto>>(cancellationToken: ct);
        return data ?? new List<ObservationDto>();
    }
    // <summary>
    /// Core API: GET /api/weather/past-forecasts?locationId=4&days=3
    /// Geçmiş N takvim gününün (bugünden önce) saatlik tahmin noktalarını alır.
    /// </summary>
    public async Task<List<ForecastHistoryPointDto>> GetPastForecastsAsync(
        ulong locationId,
        int days = 3,
        CancellationToken ct = default)
    {
        var url = $"/api/weather/past-forecasts?locationId={locationId}&days={days}";

        // JSON -> List<ForecastHistoryPointDto>
        var data = await _http.GetFromJsonAsync<List<ForecastHistoryPointDto>>(url, cancellationToken: ct);

        return data ?? new List<ForecastHistoryPointDto>();
    }
    // Core API response: { location_id: 4, inserted: 96 }
    public sealed class MlPullResult
    {
        public ulong location_id { get; set; }
        public int inserted { get; set; }
    }

    public async Task<MlPullResult> PullMlForecastAsync(CancellationToken ct)
    {
        // UI tarafında HttpClient BaseAddress Core API’ye ayarlı olmalı
        // Örn: https://localhost:7031/
        using var resp = await _http.PostAsync("api/weather/ml/pull", content: null, ct);
        resp.EnsureSuccessStatusCode();

        var data = await resp.Content.ReadFromJsonAsync<MlPullResult>(cancellationToken: ct);
        return data ?? new MlPullResult { location_id = 0, inserted = 0 };
    }
}