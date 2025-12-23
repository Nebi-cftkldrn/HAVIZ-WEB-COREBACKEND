using Microsoft.EntityFrameworkCore;

namespace WeatherCoreApi.Models.Views;

/// <summary>
/// View: vw_api_usage_daily
/// Günlük API kullanım istatistikleri
/// </summary>
[Keyless]
public class vw_api_usage_daily
{
    public DateTime usage_date { get; set; }
    public string endpoint { get; set; } = string.Empty;
    public int request_count { get; set; }
}
