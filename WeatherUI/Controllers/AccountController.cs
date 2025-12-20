using Microsoft.AspNetCore.Authentication;                 // SignInAsync / SignOutAsync
using Microsoft.AspNetCore.Authentication.Cookies;          // Cookie şeması
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;                             // Controller, IActionResult
using System.Security.Claims;                               // ClaimsIdentity/ClaimsPrincipal
using WeatherUI.Services;                                   // CoreApiAuthClient

namespace WeatherUI.Controllers;

/// <summary>
/// WebUI tarafındaki "hesap" işlemleri:
/// - Login sayfasını gösterir
/// - Login formunu alır, Core API'ye gönderir, başarılıysa WebUI'de Cookie oturumu açar
/// - Register sayfasını gösterir
/// - Register formunu alır, Core API'ye gönderir
/// - Logout yapar (cookie'yi siler)
///
/// Önemli: WebUI DB'ye bağlanmaz.
/// Tüm kayıt/giriş işlemleri Core API üzerinden yapılır.
/// </summary>
public class AccountController : Controller
{
    // Core API ile konuşan servis (HttpClient ile /api/auth/login, /api/auth/register çağırır)
    private readonly CoreApiAuthClient _auth;

    // DI ile CoreApiAuthClient otomatik gelir (Program.cs'de AddHttpClient ile kaydettik)
    public AccountController(CoreApiAuthClient auth)
    {
        _auth = auth;
    }

    // ===== ViewModel'lar =====
    // Bu VM'ler sadece WebUI View'larında form alanlarını taşımak için var.
    // "DTO" değil; DTO CoreApiAuthClient tarafında.
    public class LoginVm
    {
        public string email { get; set; } = "";
        public string password { get; set; } = "";
        public string? error { get; set; } // Hata mesajını ekrana basmak için
    }

    public class RegisterVm
    {
        public string full_name { get; set; } = "";
        public string email { get; set; } = "";
        public string password { get; set; } = "";
        public string? error { get; set; }
    }

    // -----------------------------
    // LOGIN (GET): sayfayı göster
    // GET /Account/Login
    // -----------------------------
    [HttpGet]
    public IActionResult Login()
    {
        // Boş bir model ile login sayfasını render eder.
        return View(new LoginVm());
    }

    // -----------------------------
    // LOGIN (POST): form gönderimi
    // POST /Account/Login
    // -----------------------------
    [HttpPost]
    [ValidateAntiForgeryToken] // CSRF koruması: formdan gelen token doğrulanır
    public async Task<IActionResult> Login(LoginVm vm)
    {
        // 1) Basit UI doğrulaması
        // Kullanıcı boş alan gönderirse API'ye gitmeden kullanıcıya hata gösteriyoruz.
        if (string.IsNullOrWhiteSpace(vm.email) || string.IsNullOrWhiteSpace(vm.password))
        {
            vm.error = "Email ve şifre zorunludur.";
            return View(vm);
        }

        // 2) Core API'ye login isteği gönder
        // Bu çağrı Core API'deki POST /api/auth/login endpointine gider.
        // Başarılıysa user döner, hatalıysa user null + error mesajı döner.
        var (user, error) = await _auth.LoginAsync(vm.email, vm.password);

        // 3) Core API "login başarısız" dediyse:
        // aynı sayfayı hata mesajıyla tekrar gösteririz.
        if (user is null)
        {
            vm.error = error ?? "Giriş başarısız.";
            return View(vm);
        }

        // 4) Login başarılı: WebUI tarafında COOKIE tabanlı oturum aç
        // CookieAuth şu şekilde çalışır:
        // - Biz burada kullanıcıya ait "claims" (kimlik bilgileri) üretiriz
        // - SignInAsync çağrısı tarayıcıya bir auth cookie yazar
        // - Sonraki isteklerde bu cookie ile User.Identity dolu gelir

        // Claim'ler: kullanıcı hakkında "kimlik verisi" taşır.
        // Bu bilgiler Layout'ta "Merhaba ..." gibi göstermek ve Role kontrolü yapmak için kullanılacak.
        var claims = new List<Claim>
        {
            // Kullanıcı ID: "benzersiz kimlik"
            new Claim(ClaimTypes.NameIdentifier, user.user_id.ToString()),

            // Kullanıcının ekranda görünen adı (yoksa email)
            new Claim(ClaimTypes.Name, string.IsNullOrWhiteSpace(user.full_name) ? user.email : user.full_name),

            // Email claim'i
            new Claim(ClaimTypes.Email, user.email ?? "")
        };

        // Role claim'i eklersek:
        // - User.IsInRole("admin") gibi kontroller çalışır
        // - navbar’da admin linklerini gösterebiliriz
        if (!string.IsNullOrWhiteSpace(user.role))
        {
            claims.Add(new Claim(ClaimTypes.Role, user.role!));
        }
        // Core API login response'undan gelen JWT token'ı cookie içine claim olarak koyuyoruz.
        // Böylece AuthTokenHandler sonraki isteklerde bunu okuyup Core API'ye Bearer token olarak gönderir.
        if (!string.IsNullOrWhiteSpace(user.token))
            claims.Add(new Claim("access_token", user.token));

        // ClaimsIdentity: cookie şemasıyla bir kimlik oluşturuyoruz
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        // ClaimsPrincipal: identity'yi "kullanıcı" haline getirir
        var principal = new ClaimsPrincipal(identity);

        // SignInAsync: auth cookie'yi set eder (tarayıcıya yazar)
        // Böylece kullanıcı WebUI'de giriş yapmış olur.
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal
        );

        // 5) Giriş sonrası anasayfaya yönlendir
        return RedirectToAction("Index", "Home");
    }

    // -----------------------------
    // REGISTER (GET): sayfayı göster
    // GET /Account/Register
    // -----------------------------
    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterVm());
    }

    // -----------------------------
    // REGISTER (POST): form gönderimi
    // POST /Account/Register
    // -----------------------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterVm vm)
    {
        // 1) UI doğrulaması
        if (string.IsNullOrWhiteSpace(vm.full_name) ||
            string.IsNullOrWhiteSpace(vm.email) ||
            string.IsNullOrWhiteSpace(vm.password))
        {
            vm.error = "Tüm alanlar zorunludur.";
            return View(vm);
        }

        // 2) Core API'ye register isteği gönder
        // Bu çağrı Core API'deki POST /api/auth/register endpointine gider.
        var (user, error) = await _auth.RegisterAsync(vm.full_name, vm.email, vm.password);

        // 3) Kayıt başarısızsa aynı sayfayı hata ile göster
        if (user is null)
        {
            vm.error = error ?? "Kayıt başarısız.";
            return View(vm);
        }

        // 4) Kayıt başarılı:
        // İki seçenek var:
        // A) Direkt login yapıp cookie basmak (auto-login)
        // B) Login sayfasına yönlendirmek (şu an bunu yapıyoruz)
        TempData["ok"] = "Kayıt başarılı. Şimdi giriş yapabilirsiniz.";
        return RedirectToAction(nameof(Login));
    }

    // -----------------------------
    // LOGOUT (POST): çıkış
    // POST /Account/Logout
    // -----------------------------
    /// <summary>
    /// POST /Account/Logout
    /// 
    /// Neden POST?
    /// - Logout state-changing bir işlemdir (oturumu kapatır, cookie siler).
    /// - Güvenlik için POST + AntiForgery önerilir.
    /// 
    /// Ne yapar?
    /// - CookieAuthentication scheme'ine ait cookie'yi siler.
    /// - Kullanıcı artık "authenticated" görünmez.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken] // CSRF koruması: dış sitelerden "zorla logout" yapılamasın
    [Authorize]                // Login olmamış biri logout atarsa anlamı yok; opsiyonel ama iyi
    public async Task<IActionResult> Logout()
    {
        // 1) WebUI tarafındaki auth cookie'yi siler.
        //    Bu çağrıdan sonra User.Identity artık dolu gelmez.
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        // 2) Çıkış sonrası anasayfaya dön
        return RedirectToAction("Index", "Home");
    }
}
