namespace WeatherCoreApi.Models.Entities;

public class api_log
{
    public ulong api_log_id { get; set; }

    public ulong? user_id { get; set; }

    public string endpoint { get; set; } = null!;
    public string method { get; set; } = null!;

    public DateTime request_ts { get; set; }

    public ushort status_code { get; set; }
    public uint? response_ms { get; set; }

    public string? client_ip { get; set; }
    public string? error_message { get; set; }

    // navigation
    public users? user { get; set; }
}
