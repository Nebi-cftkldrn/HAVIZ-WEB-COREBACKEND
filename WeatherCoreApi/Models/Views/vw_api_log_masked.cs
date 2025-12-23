using Microsoft.EntityFrameworkCore;

namespace WeatherCoreApi.Models.Views;

/// <summary>
/// View: vw_api_log_masked
/// API log kayıtlarında IP adreslerini maskeli gösterir
/// </summary>
[Keyless]
public class vw_api_log_masked
{
    public ulong api_log_id { get; set; }
    public ulong? user_id { get; set; }
    public string endpoint { get; set; } = string.Empty;
    public string method { get; set; } = string.Empty;
    public DateTime request_ts { get; set; }
    public ushort status_code { get; set; }
    public uint? response_ms { get; set; }
    public string? client_ip_masked { get; set; }
    public string? error_message { get; set; }
}
