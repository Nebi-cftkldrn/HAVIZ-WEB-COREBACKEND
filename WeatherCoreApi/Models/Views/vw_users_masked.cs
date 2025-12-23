using Microsoft.EntityFrameworkCore;

namespace WeatherCoreApi.Models.Views;

/// <summary>
/// View: vw_users_masked
/// Kullanıcı email adreslerini maskeli gösterir (GDPR/privacy için)
/// </summary>
[Keyless]
public class vw_users_masked
{
    public ulong user_id { get; set; }
    public string full_name { get; set; } = string.Empty;
    public string email_masked { get; set; } = string.Empty;
    public byte role_id { get; set; }
    public bool is_active { get; set; }
    public DateTime created_at { get; set; }
}
