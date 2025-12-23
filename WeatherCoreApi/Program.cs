using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;
using System.Text;
using WeatherCoreApi.Data;
using WeatherCoreApi.Services;

var builder = WebApplication.CreateBuilder(args);

// =======================================================
// 1) MVC / API Controller deste�i
// =======================================================
builder.Services.AddControllers();

// Mevcut servisler
builder.Services.AddScoped<WeatherCoreApi.Services.WeatherIngestService>();
builder.Services.AddScoped<WeatherQueryService>();
builder.Services.AddScoped<ForecastQueryService>();
builder.Services.AddScoped<MlForecastIngestService>();

// Yeni servisler (Proje gereksinimleri için)
builder.Services.AddScoped<ApiLogService>();

builder.Services.AddScoped<UserDefinedFunctionService>();

builder.Services.AddHttpClient("ml", (sp, http) =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    http.BaseAddress = new Uri(cfg["MlForecast:BaseUrl"]!);
    http.Timeout = TimeSpan.FromSeconds(20);
});


// =======================================================
// 2) Swagger (API dok�mantasyonu)
// =======================================================
builder.Services.AddEndpointsApiExplorer();

// Swagger'a JWT (Bearer) yetkilendirme ekran� eklemek i�in
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "WeatherCoreApi",
        Version = "v1"
    });

    // Swagger UI'da "Authorize" butonuna JWT token yap��t�rabilmek i�in
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Bearer {token} �eklinde gir. �rn: Bearer eyJhbGciOiJIUzI1NiIs..."
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// =======================================================
// 3) Database ba�lant�s� (EF Core + MySQL)
// =======================================================
var cs = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(cs))
    throw new InvalidOperationException("DefaultConnection bulunamad�. appsettings(.Development).json i�ini kontrol et.");

// Pomelo MySQL provider ile EF Core ba�lant�s�
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseMySql(cs, new MySqlServerVersion(new Version(8, 0, 0))));

// =======================================================
// 4) JWT Authentication (Core API'yi korumak i�in)
//    WebUI login olur -> Core API token �retir -> Admin endpointlerine token ile gidilir
// =======================================================

// appsettings.json i�inde �u alanlar olmal�:
// "Jwt": { "Issuer": "...", "Audience": "...", "Key": "..." }
var jwtKey = builder.Configuration["Jwt:Key"];
var issuer = builder.Configuration["Jwt:Issuer"];
var audience = builder.Configuration["Jwt:Audience"];

// Eksik config varsa uygulama daha ba�tan net hata versin
if (string.IsNullOrWhiteSpace(jwtKey) ||
    string.IsNullOrWhiteSpace(issuer) ||
    string.IsNullOrWhiteSpace(audience))
{
    throw new InvalidOperationException("JWT ayarlar� eksik. appsettings.json i�ine Jwt:Key, Jwt:Issuer, Jwt:Audience ekle.");
}

// Authentication �emas�n� net tan�ml�yoruz.
// Bu sayede [Authorize] �al��t���nda sistem hangi �emayla do�rulayaca��n� bilir.
builder.Services.AddAuthentication(options =>
{
    // Token do�rulamas� i�in varsay�lan �ema: JwtBearer
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;

    // Yetkisiz eri�imde challenge (401) i�in varsay�lan �ema: JwtBearer
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateIssuerSigningKey = true,
        ValidateLifetime = true,

        ValidIssuer = issuer,
        ValidAudience = audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),

        // �stersen ge�ici olarak 0 yap (saat fark� varsa anlar�z)
        ClockSkew = TimeSpan.Zero
    };

    //  Hatan�n nedenini logla (issuer mi, audience m�, signature m�)
    options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
    {
        OnAuthenticationFailed = ctx =>
        {
            Console.WriteLine("JWT AUTH FAILED: " + ctx.Exception.Message);
            Console.WriteLine(ctx.Exception.ToString());
            return Task.CompletedTask;
        }
    };
});


// Authorization (Roles gibi kontroller i�in)
builder.Services.AddAuthorization();

// =======================================================
// 5) App build
// =======================================================
var app = builder.Build();

// =======================================================
// 6) Middleware pipeline (s�ra �nemli)
// =======================================================

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();

// Authentication / Authorization s�ras� kritik!
// [Authorize] attribute'u bu middleware'lere ihtiya� duyar.
app.UseAuthentication();
app.UseAuthorization();

// Controller endpointlerini map et
app.MapControllers();

app.Run();
