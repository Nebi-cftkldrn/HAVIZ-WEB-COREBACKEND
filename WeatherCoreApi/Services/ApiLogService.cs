using Microsoft.EntityFrameworkCore;
using WeatherCoreApi.Data;
using WeatherCoreApi.Dtos;

namespace WeatherCoreApi.Services;

/// <summary>
/// api_log tablosuna kayıt atan servis (SP ile).
/// </summary>
public sealed class ApiLogService
{
    private readonly AppDbContext _db;

    public ApiLogService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Tek log kaydı ekler (SP INSERT).
    /// </summary>
    public async Task InsertAsync(ApiLogIngestDto dto, CancellationToken ct)
    {
        // Minimal validasyon (SP içinde de defaultlar var ama endpoint/method boş gelmesin)
        if (string.IsNullOrWhiteSpace(dto.endpoint))
            dto.endpoint = "/";

        if (string.IsNullOrWhiteSpace(dto.method))
            dto.method = "GET";

        // request_ts default ise UTC bas
        if (dto.request_ts == default)
            dto.request_ts = DateTime.UtcNow;

        // SP çağrısı
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
CALL sp_insert_api_log(
    {dto.user_id},
    {dto.endpoint},
    {dto.method},
    {dto.request_ts},
    {dto.status_code},
    {dto.response_ms},
    {dto.client_ip},
    {dto.error_message}
);", ct);
    }

    /// <summary>
    /// Batch insert: Node bir seferde birden çok log yollayabilir.
    /// Transaction ile daha temiz olur.
    /// </summary>
    public async Task<int> InsertBatchAsync(List<ApiLogIngestDto> list, string? fallbackClientIp, CancellationToken ct)
    {
        if (list == null || list.Count == 0) return 0;

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        foreach (var dto in list)
        {
            // client_ip gelmezse requestten gelen ip’yi bas
            if (string.IsNullOrWhiteSpace(dto.client_ip) && !string.IsNullOrWhiteSpace(fallbackClientIp))
                dto.client_ip = fallbackClientIp;

            await InsertAsync(dto, ct);
        }

        await tx.CommitAsync(ct);
        return list.Count;
    }
}
