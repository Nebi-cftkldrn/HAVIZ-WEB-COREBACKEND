using Microsoft.AspNetCore.Authentication.Cookies;
using WeatherUI.Services;

var builder = WebApplication.CreateBuilder(args);
// Session (TempData mesaj�n� Home'a ta��yaca��z)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(opt =>
{
    opt.IdleTimeout = TimeSpan.FromMinutes(5);
    opt.Cookie.HttpOnly = true;
    opt.Cookie.IsEssential = true;
});
builder.Services.AddHttpClient<CoreApiWeatherClient>(client =>
{
    var baseUrl = builder.Configuration["CoreApi:BaseUrl"];
    client.BaseAddress = new Uri(baseUrl!);
});

// Yeni client'lar (Veritabanı gereksinimleri için)
builder.Services.AddHttpClient<CoreApiViewsClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["CoreApi:BaseUrl"]!);
});
builder.Services.AddHttpClient<CoreApiFunctionsClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["CoreApi:BaseUrl"]!);
});

builder.Services.AddHttpClient<CoreApiAdminClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["CoreApi:BaseUrl"]!);
})
.AddHttpMessageHandler<AuthTokenHandler>(); // admin endpoint auth istiyorsa

// =======================================================
// 1) MVC (Controller + View) servisleri
// =======================================================
builder.Services.AddControllersWithViews();

// =======================================================
// 2) HttpContextAccessor
//    AuthTokenHandler, cookie i�indeki claims'lere eri�mek i�in
//    HttpContext'e ihtiya� duyar. Bu servis onu sa�lar.
// =======================================================
builder.Services.AddHttpContextAccessor();

// =======================================================
// 3) AuthTokenHandler
//    WebUI -> Core API isteklerinde, cookie i�indeki token'� (claim)
//    okuyup otomatik Authorization: Bearer <token> header'� ekler.
// =======================================================
builder.Services.AddTransient<AuthTokenHandler>();

// =======================================================
// 4) Core API BaseUrl okuma
//    appsettings.json i�inde �u olmal�:
//    "CoreApi": { "BaseUrl": "https://localhost:7031" }
// =======================================================
var baseUrl = builder.Configuration["CoreApi:BaseUrl"];
if (string.IsNullOrWhiteSpace(baseUrl))
{
    // BaseUrl yoksa uygulama daha ba�ta net bir hata verip dursun
    // (sonradan null reference / yanl�� URL hatas� almamak i�in)
    throw new InvalidOperationException(
        "CoreApi:BaseUrl bulunamad�. WeatherUI appsettings.json i�ine ekle: " +
        "\"CoreApi\": { \"BaseUrl\": \"https://localhost:7031\" }"
    );
}

var coreApiUri = new Uri(baseUrl);

// =======================================================
// 5) WebUI -> Core API HttpClient kay�tlar� (Typed HttpClient)
//
//    Typed HttpClient �unu bekler:
//      public CoreApiAuthClient(HttpClient http) { ... }
//    Ayn�s� CoreApiAdminClient i�in de ge�erli.
// =======================================================

// 5.a) Login/Register i�in CoreApiAuthClient
builder.Services.AddHttpClient<CoreApiAuthClient>(client =>
{
    // Core API'nin k�k adresi
    client.BaseAddress = coreApiUri;

    // �ste�e ba�l�: timeout
    client.Timeout = TimeSpan.FromSeconds(20);
})
// Token varsa eklensin; yoksa handler zaten sessizce devam eder
.AddHttpMessageHandler<AuthTokenHandler>();

// 5.b) Admin i�lemleri / di�er yetkili �a�r�lar i�in CoreApiAdminClient
// E�er AdminClient kullanm�yorsan bu blo�u silebilirsin.
builder.Services.AddHttpClient<CoreApiAdminClient>(client =>
{
    client.BaseAddress = coreApiUri;
    client.Timeout = TimeSpan.FromSeconds(20);
})
// Admin endpointleri token ister; handler otomatik Bearer ekler
.AddHttpMessageHandler<AuthTokenHandler>();

// =======================================================
// 6) Cookie Authentication (WebUI oturumu)
//
//    Burada "giri� yapt�m" bilgisini WebUI taraf�nda cookie ile tutuyoruz.
//    Core API taraf�nda ise JWT ile kimlik do�ruluyoruz.
// =======================================================
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // Giri� gerektiren sayfalara girince otomatik buraya y�nlendirir
        options.LoginPath = "/Account/Login";

        // Logout endpoint'in
        options.LogoutPath = "/Account/Logout";

        // Yetkisiz (�rn. admin de�il) eri�imlerde buraya gitsin
        options.AccessDeniedPath = "/Account/Login";

        // Cookie s�resi dolarken kullan�c� aktifse s�reyi uzat�r
        options.SlidingExpiration = true;

        // Cookie ya�am s�resi (iste�e ba�l�)
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

// =======================================================
// 7) Authorization (Role bazl� kontrol vb.)
//
//    [Authorize] ve [Authorize(Roles="admin")] attribute'leri i�in gerekir.
// =======================================================
builder.Services.AddAuthorization();

var app = builder.Build();

// =======================================================
// 8) Ortam bazl� hata y�netimi (prod/dev)
// =======================================================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// =======================================================
// 9) Middleware pipeline
// =======================================================
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseSession();
// =======================================================
// 10) Auth middleware s�ras� �nemli
//     Authentication => cookie okur, User.Identity'yi doldurur
//     Authorization  => [Authorize] kurallar�n� uygular
// =======================================================
app.UseAuthentication();
app.UseAuthorization();

// =======================================================
// 11) MVC Route
// =======================================================
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.Run();
;
