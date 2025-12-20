using WeatherCoreApi.Models.Entities;

namespace WeatherCoreApi.Models.Entities;
public class jobs
{
    public uint job_id { get; set; }
    public string job_name { get; set; } = null!;
    public string? schedule { get; set; }
    public bool is_active { get; set; }
    public DateTime created_at { get; set; }

    // navigation
    public ICollection<job_log> job_logs { get; set; } = new List<job_log>();
}

