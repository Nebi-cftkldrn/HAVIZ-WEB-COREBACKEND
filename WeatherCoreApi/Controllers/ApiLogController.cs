using Microsoft.AspNetCore.Mvc;
using WeatherCoreApi.Dtos;
using WeatherCoreApi.Services;

namespace WeatherCoreApi.Controllers;

[ApiController]
[Route("api/api-log")]
public sealed class ApiLogController : ControllerBase
{
    private readonly ApiLogService _svc;

    public ApiLogController(ApiLogService svc)
    {
        _svc = svc;
    }

    // POST /api/api-log
    [HttpPost]
    public async Task<IActionResult> Insert([FromBody] ApiLogIngestDto dto, CancellationToken ct)
    {
        // client ip'yi server tarafında da yakalayalım (node göndermese bile)
        dto.client_ip ??= HttpContext.Connection.RemoteIpAddress?.ToString();

        await _svc.InsertAsync(dto, ct);
        return Ok(new { ok = true });
    }

    // POST /api/api-log/batch
    [HttpPost("batch")]
    public async Task<IActionResult> InsertBatch([FromBody] List<ApiLogIngestDto> list, CancellationToken ct)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var count = await _svc.InsertBatchAsync(list, ip, ct);
        return Ok(new { ok = true, inserted = count });
    }
}
