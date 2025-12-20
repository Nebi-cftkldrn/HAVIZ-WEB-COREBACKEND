using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;
using System.Text;
using WeatherCoreApi.Data;

var builder = WebApplication.CreateBuilder(args);

// =======================================================
// 1) MVC / API Controller desteði
// =======================================================
builder.Services.AddControllers();
builder.Services.AddScoped<WeatherCoreApi.Services.WeatherIngestService>();

// =======================================================
// 2) Swagger (API dokümantasyonu)
// =======================================================
builder.Services.AddEndpointsApiExplorer();

// Swagger'a JWT (Bearer) yetkilendirme ekraný eklemek için
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "WeatherCoreApi",
        Version = "v1"
    });

    // Swagger UI'da "Authorize" butonuna JWT token yapýþtýrabilmek için
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Bearer {token} þeklinde gir. Örn: Bearer eyJhbGciOiJIUzI1NiIs..."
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
// 3) Database baðlantýsý (EF Core + MySQL)
// =======================================================
var cs = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(cs))
    throw new InvalidOperationException("DefaultConnection bulunamadý. appsettings(.Development).json içini kontrol et.");

// Pomelo MySQL provider ile EF Core baðlantýsý
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseMySql(cs, new MySqlServerVersion(new Version(8, 0, 0))));

// =======================================================
// 4) JWT Authentication (Core API'yi korumak için)
//    WebUI login olur -> Core API token üretir -> Admin endpointlerine token ile gidilir
// =======================================================

// appsettings.json içinde þu alanlar olmalý:
// "Jwt": { "Issuer": "...", "Audience": "...", "Key": "..." }
var jwtKey = builder.Configuration["Jwt:Key"];
var issuer = builder.Configuration["Jwt:Issuer"];
var audience = builder.Configuration["Jwt:Audience"];

// Eksik config varsa uygulama daha baþtan net hata versin
if (string.IsNullOrWhiteSpace(jwtKey) ||
    string.IsNullOrWhiteSpace(issuer) ||
    string.IsNullOrWhiteSpace(audience))
{
    throw new InvalidOperationException("JWT ayarlarý eksik. appsettings.json içine Jwt:Key, Jwt:Issuer, Jwt:Audience ekle.");
}

// Authentication þemasýný net tanýmlýyoruz.
// Bu sayede [Authorize] çalýþtýðýnda sistem hangi þemayla doðrulayacaðýný bilir.
builder.Services.AddAuthentication(options =>
{
    // Token doðrulamasý için varsayýlan þema: JwtBearer
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;

    // Yetkisiz eriþimde challenge (401) için varsayýlan þema: JwtBearer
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

        // Ýstersen geçici olarak 0 yap (saat farký varsa anlarýz)
        ClockSkew = TimeSpan.Zero
    };

    //  Hatanýn nedenini logla (issuer mi, audience mý, signature mý)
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


// Authorization (Roles gibi kontroller için)
builder.Services.AddAuthorization();

// =======================================================
// 5) App build
// =======================================================
var app = builder.Build();

// =======================================================
// 6) Middleware pipeline (sýra önemli)
// =======================================================

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();

// Authentication / Authorization sýrasý kritik!
// [Authorize] attribute'u bu middleware'lere ihtiyaç duyar.
app.UseAuthentication();
app.UseAuthorization();

// Controller endpointlerini map et
app.MapControllers();

app.Run();
