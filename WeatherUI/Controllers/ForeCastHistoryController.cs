using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WeatherUI.Services;

namespace WeatherUI.Controllers;

[Authorize] // navbar sadece girişte gösteriyordun, uyumlu olsun
public sealed class ForecastHistoryController : Controller
{
    private readonly CoreApiWeatherClient _api;

    public ForecastHistoryController(CoreApiWeatherClient api)
    {
        _api = api;
    }

    /// <summary>
    /// UI: /ForecastHistory
    /// Geçmiş 3 gün tahmin grafiği.
    /// </summary>
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        // Şimdilik sabit: senin DB’de zaten location_id=4 kullanıyorsun.
        // İstersen config’ten okuturuz.
        const ulong locationId = 4;
        const int days = 3;

        var list = await _api.GetPastForecastsAsync(locationId, days, ct);
        return View(list);
    }
}
