using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WeatherUI.Services;

namespace WeatherUI.Controllers;

[Authorize(Roles = "admin")]
public class AdminController : Controller
{
    private readonly CoreApiAdminClient _api;
    private readonly CoreApiViewsClient _viewsApi;
    private readonly CoreApiFunctionsClient _functionsApi;

    public AdminController(
        CoreApiAdminClient api,
        CoreApiViewsClient viewsApi,
        CoreApiFunctionsClient functionsApi)
    {
        _api = api;
        _viewsApi = viewsApi;
        _functionsApi = functionsApi;
    }

    public async Task<IActionResult> Index()
    {
        try
        {
            var users = await _api.GetUsersAsync();
            return View(users);
        }
        catch
        {
            TempData["Err"] = "Core API'ye ulaşılamadı veya token gönderilemedi.";
            return View(new List<CoreApiAdminClient.AdminUserRowDto>());
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(ulong id, bool is_active)
    {
        var ok = await _api.SetActiveAsync(id, is_active);
        TempData[ok ? "Ok" : "Err"] = ok ? "Durum güncellendi." : "Durum güncellenemedi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(ulong id)
    {
        var ok = await _api.DeleteAsync(id);
        TempData[ok ? "Ok" : "Err"] = ok ? "Kullanıcı silindi." : "Kullanıcı silinemedi.";
        return RedirectToAction(nameof(Index));
    }

    // =======================================================
    // Yeni Sayfalar: Views, Functions, Stats
    // =======================================================

    /// <summary>
    /// Admin/DatabaseViews - Veritabanı View'ları gösterme sayfası
    /// </summary>
    public async Task<IActionResult> DatabaseViews()
    {
        try
        {
            var currentWeather = await _viewsApi.GetCurrentWeatherAsync();
            var last7Days = await _viewsApi.GetLast7DaysObservationsAsync();
            var apiUsage = await _viewsApi.GetApiUsageDailyAsync(7);

            var model = new DatabaseViewsViewModel
            {
                CurrentWeather = currentWeather.data.FirstOrDefault(),
                Last7DaysCount = last7Days.count,
                ApiUsageStats = apiUsage.data.Take(10).ToList()
            };

            return View(model);
        }
        catch (Exception ex)
        {
            TempData["Err"] = $"View'lar yüklenemedi: {ex.Message}";
            return View(new DatabaseViewsViewModel());
        }
    }

    /// <summary>
    /// Admin/DatabaseFunctions - MySQL Function'ları test etme sayfası
    /// </summary>
    public IActionResult DatabaseFunctions()
    {
        return View(new DatabaseFunctionsViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TestFeelsLike(decimal temp, int humidity, decimal wind)
    {
        try
        {
            var result = await _functionsApi.CalculateFeelsLikeAsync(temp, humidity, wind);
            TempData["FunctionResult"] = $"Hissedilen Sıcaklık: {result.result.feels_like_c:F1}°C";
        }
        catch (Exception ex)
        {
            TempData["Err"] = $"Function hatası: {ex.Message}";
        }
        return RedirectToAction(nameof(DatabaseFunctions));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TestWindDirection(int degrees)
    {
        try
        {
            var result = await _functionsApi.GetWindDirectionAsync(degrees);
            TempData["WindResult"] = $"Rüzgar Yönü: {result.result.wind_dir_text} ({degrees}°)";
        }
        catch (Exception ex)
        {
            TempData["Err"] = $"Function hatası: {ex.Message}";
        }
        return RedirectToAction(nameof(DatabaseFunctions));
    }

    /// <summary>
    /// Admin/DatabaseStats - Veritabanı istatistikleri
    /// </summary>
    public async Task<IActionResult> DatabaseStats()
    {
        try
        {
            var usersMasked = await _viewsApi.GetUsersMaskedAsync();
            var apiLogs = await _viewsApi.GetApiLogMaskedAsync(50);
            var apiUsage = await _viewsApi.GetApiUsageDailyAsync(30);

            var model = new DatabaseStatsViewModel
            {
                TotalUsers = usersMasked.count,
                RecentApiLogs = apiLogs.data,
                ApiUsageDaily = apiUsage.data
            };

            return View(model);
        }
        catch (Exception ex)
        {
            TempData["Err"] = $"İstatistikler yüklenemedi: {ex.Message}";
            return View(new DatabaseStatsViewModel());
        }
    }

    // ViewModels
    public class DatabaseViewsViewModel
    {
        public CoreApiViewsClient.CurrentWeatherDto? CurrentWeather { get; set; }
        public int Last7DaysCount { get; set; }
        public List<CoreApiViewsClient.ApiUsageDto> ApiUsageStats { get; set; } = new();
    }

    public class DatabaseFunctionsViewModel
    {
        public decimal Temperature { get; set; } = 20;
        public int Humidity { get; set; } = 65;
        public decimal WindSpeed { get; set; } = 15;
        public int WindDegrees { get; set; } = 45;
    }

    public class DatabaseStatsViewModel
    {
        public int TotalUsers { get; set; }
        public List<CoreApiViewsClient.ApiLogMaskedDto> RecentApiLogs { get; set; } = new();
        public List<CoreApiViewsClient.ApiUsageDto> ApiUsageDaily { get; set; } = new();
    }
}
