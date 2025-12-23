using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WeatherCoreApi.Data;

namespace WeatherCoreApi.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(Roles = "admin")] // ✅ sadece admin token ile erişilir
public class AdminUsersController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminUsersController(AppDbContext db)
    {
        _db = db;
    }

    // =========================
    // 1) Kullanıcıları Listele
    // GET /api/admin/users
    // =========================
    [HttpGet]
    public async Task<IActionResult> GetUsers()
    {
        var list = await _db.users
            .AsNoTracking()
            .Join(_db.roles,
                u => u.role_id,
                r => r.role_id,
                (u, r) => new
                {
                    u.user_id,
                    u.full_name,
                    u.email,
                    u.is_active,
                    u.created_at,
                    role = r.role_name
                })
            .OrderByDescending(x => x.user_id)
            .ToListAsync();

        return Ok(list);
    }

    // =========================
    // 2) Aktif/Pasif Yap
    // PATCH /api/admin/users/{id}/active
    // Body: { "is_active": true/false }
    // =========================
    public record SetActiveRequest(bool is_active);

    [HttpPatch("{id:long}/active")]
    public async Task<IActionResult> SetActive(long id, [FromBody] SetActiveRequest req)
    {
        if (id <= 0)
            return BadRequest("Geçersiz kullanıcı id.");

        // DB'de user_id ulong; burada long ile eşleştiriyoruz
        var user = await _db.users.FirstOrDefaultAsync(x => (long)x.user_id == id);
        if (user is null)
            return NotFound("Kullanıcı bulunamadı.");

        // Admin’i pasif etmeyi engelle (tek admin kuralı)
        var roleName = await _db.roles
            .AsNoTracking()
            .Where(r => r.role_id == user.role_id)
            .Select(r => r.role_name)
            .FirstOrDefaultAsync();

        if (roleName == "admin" && req.is_active == false)
            return BadRequest("Admin kullanıcı pasif yapılamaz.");

        user.is_active = req.is_active;
        await _db.SaveChangesAsync();

        return Ok(new
        {
            user.user_id,
            user.email,
            user.is_active
        });
    }

    // =========================
    // 3) Kullanıcı Sil
    // DELETE /api/admin/users/{id}
    // =========================
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        if (id <= 0)
            return BadRequest("Geçersiz kullanıcı id.");

        var user = await _db.users.FirstOrDefaultAsync(x => (long)x.user_id == id);
        if (user is null)
            return NotFound("Kullanıcı bulunamadı.");

        // Admin’i silmeyi engelle (tek admin kuralı)
        var roleName = await _db.roles
            .AsNoTracking()
            .Where(r => r.role_id == user.role_id)
            .Select(r => r.role_name)
            .FirstOrDefaultAsync();

        if (roleName == "admin")
            return BadRequest("Admin kullanıcı silinemez.");

        _db.users.Remove(user);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            deleted = true,
            user_id = id
        });
    }
    [HttpGet("recent")]
    public async Task<IActionResult> GetRecentUsers([FromQuery] int take = 3, CancellationToken ct = default)
    {
        // ✅ Güvenlik: 1..20 arası
        take = Math.Clamp(take, 1, 20);

        // ✅ Son kayıt olan kullanıcılar (created_at DESC)
        var list = await _db.users
            .AsNoTracking()
            .OrderByDescending(x => x.created_at)
            .Take(take)
            .Select(x => new
            {
                x.user_id,
                x.full_name,
                x.email,
                x.created_at,
                role_name = x.role.role_name
            })
            .ToListAsync(ct);

        return Ok(list);
    }

}
