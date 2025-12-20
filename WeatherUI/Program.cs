using Microsoft.AspNetCore.Authentication.Cookies;
using WeatherUI.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient<CoreApiWeatherClient>(client =>
{
    var baseUrl = builder.Configuration["CoreApi:BaseUrl"];
    client.BaseAddress = new Uri(baseUrl!);
});
// =======================================================
// 1) MVC (Controller + View) servisleri
// =======================================================
builder.Services.AddControllersWithViews();

// =======================================================
// 2) HttpContextAccessor
//    AuthTokenHandler, cookie içindeki claims'lere eriþmek için
//    HttpContext'e ihtiyaç duyar. Bu servis onu saðlar.
// =======================================================
builder.Services.AddHttpContextAccessor();

// =======================================================
// 3) AuthTokenHandler
//    WebUI -> Core API isteklerinde, cookie içindeki token'ý (claim)
//    okuyup otomatik Authorization: Bearer <token> header'ý ekler.
// =======================================================
builder.Services.AddTransient<AuthTokenHandler>();

// =======================================================
// 4) Core API BaseUrl okuma
//    appsettings.json içinde þu olmalý:
//    "CoreApi": { "BaseUrl": "https://localhost:7031" }
// =======================================================
var baseUrl = builder.Configuration["CoreApi:BaseUrl"];
if (string.IsNullOrWhiteSpace(baseUrl))
{
    // BaseUrl yoksa uygulama daha baþta net bir hata verip dursun
    // (sonradan null reference / yanlýþ URL hatasý almamak için)
    throw new InvalidOperationException(
        "CoreApi:BaseUrl bulunamadý. WeatherUI appsettings.json içine ekle: " +
        "\"CoreApi\": { \"BaseUrl\": \"https://localhost:7031\" }"
    );
}

var coreApiUri = new Uri(baseUrl);

// =======================================================
// 5) WebUI -> Core API HttpClient kayýtlarý (Typed HttpClient)
//
//    Typed HttpClient þunu bekler:
//      public CoreApiAuthClient(HttpClient http) { ... }
//    Aynýsý CoreApiAdminClient için de geçerli.
// =======================================================

// 5.a) Login/Register için CoreApiAuthClient
builder.Services.AddHttpClient<CoreApiAuthClient>(client =>
{
    // Core API'nin kök adresi
    client.BaseAddress = coreApiUri;

    // Ýsteðe baðlý: timeout
    client.Timeout = TimeSpan.FromSeconds(20);
})
// Token varsa eklensin; yoksa handler zaten sessizce devam eder
.AddHttpMessageHandler<AuthTokenHandler>();

// 5.b) Admin iþlemleri / diðer yetkili çaðrýlar için CoreApiAdminClient
// Eðer AdminClient kullanmýyorsan bu bloðu silebilirsin.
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
//    Burada "giriþ yaptým" bilgisini WebUI tarafýnda cookie ile tutuyoruz.
//    Core API tarafýnda ise JWT ile kimlik doðruluyoruz.
// =======================================================
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // Giriþ gerektiren sayfalara girince otomatik buraya yönlendirir
        options.LoginPath = "/Account/Login";

        // Logout endpoint'in
        options.LogoutPath = "/Account/Logout";

        // Yetkisiz (örn. admin deðil) eriþimlerde buraya gitsin
        options.AccessDeniedPath = "/Account/Login";

        // Cookie süresi dolarken kullanýcý aktifse süreyi uzatýr
        options.SlidingExpiration = true;

        // Cookie yaþam süresi (isteðe baðlý)
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

// =======================================================
// 7) Authorization (Role bazlý kontrol vb.)
//
//    [Authorize] ve [Authorize(Roles="admin")] attribute'leri için gerekir.
// =======================================================
builder.Services.AddAuthorization();

var app = builder.Build();

// =======================================================
// 8) Ortam bazlý hata yönetimi (prod/dev)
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

// =======================================================
// 10) Auth middleware sýrasý önemli
//     Authentication => cookie okur, User.Identity'yi doldurur
//     Authorization  => [Authorize] kurallarýný uygular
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
