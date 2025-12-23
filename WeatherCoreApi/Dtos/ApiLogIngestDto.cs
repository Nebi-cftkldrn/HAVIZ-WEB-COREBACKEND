namespace WeatherCoreApi.Dtos;

public sealed class ApiLogIngestDto
{
    public ulong? user_id { get; set; }          // opsiyonel
    public string endpoint { get; set; } = null!;
    public string method { get; set; } = null!;

    public DateTime request_ts { get; set; }     // göndermezsen servis UTC basıyor
    public ushort status_code { get; set; }
    public uint? response_ms { get; set; }

    public string? client_ip { get; set; }
    public string? error_message { get; set; }
}
