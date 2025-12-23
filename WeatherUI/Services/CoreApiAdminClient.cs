using System.Net.Http.Json;
using WeatherUI.Models.Dtos;

namespace WeatherUI.Services;

public class CoreApiAdminClient
{
    private readonly HttpClient _http;

    //  Typed HttpClient için gereken constructor bu:
    public CoreApiAdminClient(HttpClient http)
    {
        _http = http;
    }

    public record AdminUserRowDto(
        ulong user_id,
        string full_name,
        string email,
        bool is_active,
        DateTime created_at,
        string role
    );

    public record SetActiveRequest(bool is_active);

    public async Task<List<AdminUserRowDto>> GetUsersAsync()
        => await _http.GetFromJsonAsync<List<AdminUserRowDto>>("/api/admin/users")
           ?? new List<AdminUserRowDto>();

    public async Task<bool> SetActiveAsync(ulong id, bool isActive)
    {
        var res = await _http.PatchAsJsonAsync($"/api/admin/users/{(long)id}/active",
            new SetActiveRequest(isActive));

        return res.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteAsync(ulong id)
    {
        var res = await _http.DeleteAsync($"/api/admin/users/{(long)id}");
        return res.IsSuccessStatusCode;
    }
    public async Task<List<RecentUserDto>> GetRecentUsersAsync(int take = 3, CancellationToken ct = default)
    {
        if (take <= 0) take = 3;
        if (take > 20) take = 20;

        var url = $"/api/admin/users/recent?take={take}";

        try
        {
            var data = await _http.GetFromJsonAsync<List<RecentUserDto>>(url, cancellationToken: ct);
            return data ?? new List<RecentUserDto>();
        }
        catch
        {
            return new List<RecentUserDto>();
        }
    }

}
