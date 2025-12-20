namespace WeatherCoreApi.Models.Entities;

public class users
{
    public ulong user_id { get; set; }
    public string full_name { get; set; } = null!;
    public string email { get; set; } = null!;
    public string password_hash { get; set; } = null!;
    public byte role_id { get; set; }
    public bool is_active { get; set; }
    public DateTime created_at { get; set; }

    public roles? role { get; set; } // navigation (isteğe bağlı ama işe yarar)
}
