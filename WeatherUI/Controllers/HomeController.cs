using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WeatherUI.Models;
using WeatherUI.Services;

namespace WeatherUI.Controllers
{
    public class HomeController : Controller
    {
        private readonly CoreApiWeatherClient _weather;

        public HomeController(CoreApiWeatherClient weather)
        {
            _weather = weather;
        }

        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var next3 = await _weather.GetNext3DaysAsync(ct);
            return View(next3);
        }

        public IActionResult About()
        {
            ViewData["Title"] = "Hakkýnda";
            return View();
        }


        public IActionResult Contact()
        {
            ViewData["Title"] = "Ýletiþim";
            return View();
        }
    }
}
