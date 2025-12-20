namespace WeatherCoreApi.Models.Entities;

public class job_log
{
    public ulong job_log_id { get; set; }

    public uint job_id { get; set; }

    public DateTime started_at { get; set; }
    public DateTime? ended_at { get; set; }

    // MySQL ENUM('SUCCESS','FAIL') -> string olarak tutmak en sorunsuz MVP yaklaşımı
    public string status { get; set; } = null!;

    public string? details { get; set; }

    // navigation
    public jobs? job { get; set; }
}

