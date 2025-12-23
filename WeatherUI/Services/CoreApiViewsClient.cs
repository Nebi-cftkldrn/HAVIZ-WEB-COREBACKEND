using System.Net.Http.Json;

namespace WeatherUI.Services;

/// <summary>
/// Core API View endpoint'leri için client
/// </summary>
public class CoreApiViewsClient
{
    private readonly HttpClient _http;

    public CoreApiViewsClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<ViewResponseDto<CurrentWeatherDto>> GetCurrentWeatherAsync(ulong? locationId = null, CancellationToken ct = default)
    {
        var url = locationId.HasValue
            ? $"/api/views/current-weather?locationId={locationId}"
            : "/api/views/current-weather";

        return await _http.GetFromJsonAsync<ViewResponseDto<CurrentWeatherDto>>(url, ct)
            ?? new ViewResponseDto<CurrentWeatherDto>();
    }

    public async Task<ViewResponseDto<ForecastDto>> GetTodayForecastAsync(ulong? locationId = null, CancellationToken ct = default)
    {
        var url = locationId.HasValue
            ? $"/api/views/today-forecast?locationId={locationId}"
            : "/api/views/today-forecast";

        return await _http.GetFromJsonAsync<ViewResponseDto<ForecastDto>>(url, ct)
            ?? new ViewResponseDto<ForecastDto>();
    }

    public async Task<ViewResponseDto<ObservationDto>> GetLast7DaysObservationsAsync(ulong? locationId = null, CancellationToken ct = default)
    {
        var url = locationId.HasValue
            ? $"/api/views/observations-last-7days?locationId={locationId}"
            : "/api/views/observations-last-7days";

        return await _http.GetFromJsonAsync<ViewResponseDto<ObservationDto>>(url, ct)
            ?? new ViewResponseDto<ObservationDto>();
    }

    public async Task<ApiUsageResponseDto> GetApiUsageDailyAsync(int days = 7, CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<ApiUsageResponseDto>($"/api/views/api-usage-daily?days={days}", ct)
            ?? new ApiUsageResponseDto();
    }

    public async Task<UsersMaskedResponseDto> GetUsersMaskedAsync(CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<UsersMaskedResponseDto>("/api/views/users-masked", ct)
            ?? new UsersMaskedResponseDto();
    }

    public async Task<ApiLogMaskedResponseDto> GetApiLogMaskedAsync(int limit = 100, CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<ApiLogMaskedResponseDto>($"/api/views/api-log-masked?limit={limit}", ct)
            ?? new ApiLogMaskedResponseDto();
    }

    // DTO'lar
    public record ViewResponseDto<T>(ulong location_id, int count, List<T> data)
    {
        public ViewResponseDto() : this(0, 0, new List<T>()) { }
    }

    public record ApiUsageResponseDto(int days, int count, List<ApiUsageDto> data)
    {
        public ApiUsageResponseDto() : this(0, 0, new List<ApiUsageDto>()) { }
    }

    public record UsersMaskedResponseDto(int count, List<UserMaskedDto> data)
    {
        public UsersMaskedResponseDto() : this(0, new List<UserMaskedDto>()) { }
    }

    public record ApiLogMaskedResponseDto(int limit, int count, List<ApiLogMaskedDto> data)
    {
        public ApiLogMaskedResponseDto() : this(0, 0, new List<ApiLogMaskedDto>()) { }
    }

    // View DTO modelleri
    public record CurrentWeatherDto(
        ulong observation_id,
        ulong location_id,
        DateTime observed_at,
        decimal? temperature_c,
        byte? humidity_pct,
        byte? cloud_cover_pct,
        decimal? wind_speed_kmh,
        ushort? wind_dir_deg,
        decimal? precip_mm
    );

    public record ForecastDto(
        ulong forecast_id,
        ulong location_id,
        DateTime generated_at,
        DateTime forecast_for,
        decimal? temperature_c,
        byte? humidity_pct,
        byte? cloud_cover_pct,
        decimal? wind_speed_kmh,
        decimal? precip_mm
    );

    public record ObservationDto(
        ulong observation_id,
        ulong location_id,
        DateTime observed_at,
        decimal? temperature_c,
        byte? humidity_pct,
        byte? cloud_cover_pct,
        decimal? wind_speed_kmh,
        ushort? wind_dir_deg,
        decimal? precip_mm
    );

    public record ApiUsageDto(
        DateTime usage_date,
        string endpoint,
        int request_count
    );

    public record UserMaskedDto(
        ulong user_id,
        string full_name,
        string email_masked,
        byte role_id,
        bool is_active,
        DateTime created_at
    );

    public record ApiLogMaskedDto(
        ulong api_log_id,
        ulong? user_id,
        string endpoint,
        string method,
        DateTime request_ts,
        ushort status_code,
        uint? response_ms,
        string? client_ip_masked,
        string? error_message
    );
}
