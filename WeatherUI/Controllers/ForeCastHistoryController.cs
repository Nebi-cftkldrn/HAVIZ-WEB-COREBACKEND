using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WeatherUI.Controllers;

[Authorize] // sadece giriş yapanlar görebilsin
public class ForecastHistoryController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        // Şimdilik boş sayfa
        return View();
    }
}
