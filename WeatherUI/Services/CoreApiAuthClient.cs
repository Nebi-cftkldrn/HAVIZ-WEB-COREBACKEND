using System.Net.Http.Json;

namespace WeatherUI.Services;

/// <summary>
/// WebUI -> Core API auth istemcisi.
/// AccountController şu şekilde kullandığı için:
///   var (user, error) = await _auth.LoginAsync(...)
/// bu sınıf metotları tuple döndürür.
/// </summary>
public class CoreApiAuthClient
{
    private readonly HttpClient _http;

    /// <summary>
    /// Typed HttpClient için zorunlu ctor.
    /// Program.cs'de AddHttpClient<CoreApiAuthClient>() ile register edilince
    /// DI buraya otomatik HttpClient verir.
    /// </summary>
    public CoreApiAuthClient(HttpClient http)
    {
        _http = http;
    }

    // ===== Request DTO'lar (Core API'nin beklediği body) =====
    public sealed record LoginRequest(string email, string password);
    public sealed record RegisterRequest(string full_name, string email, string password);

    // ===== Response DTO (Core API'nin döndürdüğü alanlar) =====
    // Login response: user_id, full_name, email, role, token
    // Register response: user_id, full_name, email, role (token olmayabilir)
    public sealed record AuthResponse(
        ulong user_id,
        string full_name,
        string email,
        string role,
        string? token
    );

    /// <summary>
    /// Core API: POST /api/auth/login
    /// Başarılıysa (user, null) döner.
    /// Hatalıysa (null, hataMesajı) döner.
    /// </summary>
    public async Task<(AuthResponse? user, string? error)> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        using var res = await _http.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), ct);

        if (!res.IsSuccessStatusCode)
        {
            // Core API bazen string hata mesajı döndürüyor, bazen boş dönüyor.
            var text = await SafeReadString(res, ct);
            if (string.IsNullOrWhiteSpace(text))
                text = res.StatusCode == System.Net.HttpStatusCode.Unauthorized
                    ? "Email veya şifre hatalı."
                    : $"Giriş başarısız. ({(int)res.StatusCode})";

            return (null, text.Trim('"')); // "..." gelirse tırnakları kırpıyoruz
        }

        var user = await res.Content.ReadFromJsonAsync<AuthResponse>(cancellationToken: ct);
        return (user, null);
    }

    /// <summary>
    /// Core API: POST /api/auth/register
    /// Başarılıysa (user, null) döner.
    /// Hatalıysa (null, hataMesajı) döner.
    /// </summary>
    public async Task<(AuthResponse? user, string? error)> RegisterAsync(string fullName, string email, string password, CancellationToken ct = default)
    {
        using var res = await _http.PostAsJsonAsync("/api/auth/register", new RegisterRequest(fullName, email, password), ct);

        if (!res.IsSuccessStatusCode)
        {
            var text = await SafeReadString(res, ct);
            if (string.IsNullOrWhiteSpace(text))
                text = $"Kayıt başarısız. ({(int)res.StatusCode})";

            return (null, text.Trim('"'));
        }

        var user = await res.Content.ReadFromJsonAsync<AuthResponse>(cancellationToken: ct);
        return (user, null);
    }

    private static async Task<string> SafeReadString(HttpResponseMessage res, CancellationToken ct)
    {
        try { return await res.Content.ReadAsStringAsync(ct); }
        catch { return ""; }
    }
}

