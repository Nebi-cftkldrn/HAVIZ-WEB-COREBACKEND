using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;      // JWT token üretmek için
using System.Security.Claims;               // Claim (user_id, role, email vb.) eklemek için
using Microsoft.IdentityModel.Tokens;       // Token imzalama/validasyon tipleri
using System.Text;                          // Key'i byte[] çevirmek için
using WeatherCoreApi.Data;
using WeatherCoreApi.Models.Entities;       // users, roles entity'lerin burada

namespace WeatherCoreApi.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    // DbContext: DB ile konuşmak için (users/roles tabloları)
    private readonly AppDbContext _db;

    // IConfiguration: appsettings.json içindeki Jwt:Key/Issuer/Audience gibi ayarları okumak için
    private readonly IConfiguration _config;

    public AuthController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    // ============================================================
    // DTO'lar (Request modelleri)
    // ============================================================
    // Login isteğinde client'tan beklediğimiz JSON:
    // { "email": "...", "password": "..." }
    public record LoginRequest(string email, string password);

    // Register isteğinde client'tan beklediğimiz JSON:
    // { "full_name": "...", "email": "...", "password": "..." }
    public record RegisterRequest(string full_name, string email, string password);

    // ============================================================
    // POST /api/auth/register
    // - Her zaman "user" rolünde kullanıcı oluşturur (admin asla olmaz)
    // - Şifreyi BCrypt ile hashleyip DB'ye password_hash alanına yazar
    // ============================================================
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        // 1) Basit validasyonlar (MVP seviyesinde)
        if (string.IsNullOrWhiteSpace(req.full_name))
            return BadRequest("Ad Soyad zorunludur.");

        if (string.IsNullOrWhiteSpace(req.email))
            return BadRequest("Email zorunludur.");

        if (string.IsNullOrWhiteSpace(req.password) || req.password.Length < 6)
            return BadRequest("Şifre en az 6 karakter olmalı.");

        // 2) Email normalize (trim + lower)
        // DB'de unique email var, ama burada önceden kontrol edip daha düzgün hata döndürürüz.
        var emailNormalized = req.email.Trim().ToLowerInvariant();

        // 3) Email daha önce kayıtlı mı?
        var emailExists = await _db.users
            .AsNoTracking() // okuma performansı için takip kapalı
            .AnyAsync(x => x.email == emailNormalized);

        if (emailExists)
            return Conflict("Bu email zaten kayıtlı.");

        // 4) "user" rolünün role_id'sini bul (admin oluşturmayı engelleyen kritik nokta)
        // roles tablosunda seed olarak: ('admin'), ('user') vardı.
        var userRoleId = await _db.roles
            .AsNoTracking()
            .Where(r => r.role_name == "user")
            .Select(r => r.role_id)
            .FirstOrDefaultAsync();

        if (userRoleId == 0)
            return StatusCode(500, "Sistemde 'user' rolü bulunamadı.");

        // 5) Şifreyi hashle (düz şifre asla DB'ye yazılmaz)
        var hash = BCrypt.Net.BCrypt.HashPassword(req.password);

        // 6) DB entity oluştur
        var newUser = new users
        {
            full_name = req.full_name.Trim(),
            email = emailNormalized,
            password_hash = hash,
            role_id = userRoleId,
            is_active = true
            // created_at DB'de default CURRENT_TIMESTAMP ise burada set etmeyebiliriz
        };

        // 7) Kaydet
        _db.users.Add(newUser);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Aynı anda iki istek gelirse unique index patlayabilir
            return Conflict("Bu email zaten kayıtlı.");
        }

        // 8) Güvenli response (password_hash dönmüyoruz!)
        return Ok(new
        {
            user_id = newUser.user_id,
            full_name = newUser.full_name,
            email = newUser.email,
            role = "user"
        });
    }

    // ============================================================
    // POST /api/auth/login
    // - Email + şifre doğrular
    // - Kullanıcı aktif değilse girişe izin vermez
    // - Başarılıysa JWT üretir ve token döner
    // ============================================================
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        // 1) Validasyon
        if (string.IsNullOrWhiteSpace(req.email) || string.IsNullOrWhiteSpace(req.password))
            return BadRequest("Email ve şifre zorunludur.");

        // 2) Email normalize
        var emailNormalized = req.email.Trim().ToLowerInvariant();

        // 3) Kullanıcıyı bul (aktif olmalı)
        var user = await _db.users
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.email == emailNormalized && x.is_active);

        if (user is null)
            return Unauthorized("Email veya şifre hatalı.");

        // 4) Şifre doğrulama (BCrypt)
        var ok = BCrypt.Net.BCrypt.Verify(req.password, user.password_hash);
        if (!ok)
            return Unauthorized("Email veya şifre hatalı.");

        // 5) Kullanıcının rol adını bul (admin/user)
        var roleName = await _db.roles
            .AsNoTracking()
            .Where(r => r.role_id == user.role_id)
            .Select(r => r.role_name)
            .FirstOrDefaultAsync();

        roleName ??= "user";

        // ============================================================
        // 6) JWT üretimi
        // ============================================================

        // appsettings.json'dan JWT ayarlarını oku
        var jwtKey = _config["Jwt:Key"];
        var issuer = _config["Jwt:Issuer"];
        var audience = _config["Jwt:Audience"];

        if (string.IsNullOrWhiteSpace(jwtKey) ||
            string.IsNullOrWhiteSpace(issuer) ||
            string.IsNullOrWhiteSpace(audience))
        {
            // JWT config yoksa sistem doğru çalışmaz
            return StatusCode(500, "JWT ayarları eksik. appsettings.json içindeki Jwt bölümünü kontrol et.");
        }

        // Token içine gömülecek kimlik bilgileri (claims)
        // Core API daha sonra [Authorize(Roles="admin")] gibi kontrolleri bu claim'lerden yapacak.
        var claims = new List<Claim>
        {
            // Kullanıcı id (string olarak)
            new Claim(ClaimTypes.NameIdentifier, user.user_id.ToString()),

            // Kullanıcı adı (opsiyonel ama faydalı)
            new Claim(ClaimTypes.Name, user.full_name),

            // Email
            new Claim(ClaimTypes.Email, user.email),

            // Role (admin/user)
            new Claim(ClaimTypes.Role, roleName)
        };

        // JWT imzası için symmetric key oluştur
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

        // İmzalama tipi (HMAC SHA256)
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // JWT token oluştur (expires: 6 saat)
        var tokenObj = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(6),
            signingCredentials: creds
        );

        // String'e çevir (client'ın kullanacağı token bu)
        var tokenString = new JwtSecurityTokenHandler().WriteToken(tokenObj);

        // 7) Response: artık token dönüyor
        return Ok(new
        {
            user_id = user.user_id,
            full_name = user.full_name,
            email = user.email,
            role = roleName,
            token = tokenString
        });
    }
}
