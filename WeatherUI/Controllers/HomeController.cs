using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WeatherUI.Models;
using WeatherUI.Models.ViewModels;
using WeatherUI.Services;
using static System.Formats.Asn1.AsnWriter;

namespace WeatherUI.Controllers
{
    public class HomeController : Controller
    {
        private readonly CoreApiWeatherClient _weather;

        public HomeController(CoreApiWeatherClient weather)
        {
            _weather = weather;
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> PullMlForecast(CancellationToken ct)
        {
            try
            {
                // Core API endpoint: POST /api/weather/ml/pull
                var result = await _weather.PullMlForecastAsync(ct);

                TempData["Ok"] = $"ML tahmin çekildi. Eklenen kayýt: {result.inserted}";
            }
            catch (HttpRequestException ex)
            {
                TempData["Err"] = $"ML tahmin çekilemedi: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Index(CancellationToken ct)
        {
            // Ayný anda 2 endpoint'e istek atalým (hýzlý)
            var next3Task = _weather.GetNext3DaysAsync(ct);

            // Sen “4 mantýklý” demiþtin; istersen bunu config’ten alýrsýn
            var obsTask = _weather.GetLastDaysObservationsAsync(days: 3, locationId: 4, ct);

            await Task.WhenAll(next3Task, obsTask);

            // View’in beklediði HomeDashboardVm’yi doldur
            var vm = new HomeDashboardVm
            {
                Next3Days = next3Task.Result,
                Last3DaysObservations = obsTask.Result
            };

            // Artýk View doðru modeli alacak
            return View(vm);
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
