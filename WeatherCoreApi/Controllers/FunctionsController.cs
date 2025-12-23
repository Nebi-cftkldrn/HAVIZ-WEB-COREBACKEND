using Microsoft.AspNetCore.Mvc;
using WeatherCoreApi.Services;

namespace WeatherCoreApi.Controllers;

/// <summary>
/// Kullanıcı Tanımlı Fonksiyon (UDF) kullanımı için endpoint'ler
/// Proje gereksinimleri: En az 2 kullanıcı tanımlı fonksiyon (10 puan)
/// </summary>
[ApiController]
[Route("api/functions")]
public class FunctionsController : ControllerBase
{
    private readonly UserDefinedFunctionService _funcService;

    public FunctionsController(UserDefinedFunctionService funcService)
    {
        _funcService = funcService;
    }

    /// <summary>
    /// GET /api/functions/feels-like
    /// FUNCTION 1: fn_feels_like
    /// Hissedilen sıcaklığı hesaplar
    /// </summary>
    /// <param name="temp">Sıcaklık (°C)</param>
    /// <param name="humidity">Nem (%)</param>
    /// <param name="wind">Rüzgar hızı (km/h)</param>
    [HttpGet("feels-like")]
    public async Task<IActionResult> CalculateFeelsLike(
        [FromQuery] decimal? temp,
        [FromQuery] int? humidity,
        [FromQuery] decimal? wind,
        CancellationToken ct)
    {
        if (!temp.HasValue || !humidity.HasValue || !wind.HasValue)
        {
            return BadRequest(new
            {
                error = "temp, humidity, wind parametreleri gerekli",
                example = "/api/functions/feels-like?temp=20&humidity=65&wind=15"
            });
        }

        try
        {
            var result = await _funcService.CalculateFeelsLikeAsync(temp, humidity, wind, ct);

            return Ok(new
            {
                function = "fn_feels_like",
                inputs = new
                {
                    temperature_c = temp,
                    humidity_pct = humidity,
                    wind_speed_kmh = wind
                },
                result = new
                {
                    feels_like_c = result,
                    formula = "temp - ((100 - humidity) / 5) - (wind / 10)"
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                error = "Function execution failed",
                message = ex.Message
            });
        }
    }

    /// <summary>
    /// GET /api/functions/wind-direction
    /// FUNCTION 2: fn_wind_dir_text
    /// Rüzgar yönünü derece -> metin olarak döndürür
    /// </summary>
    /// <param name="deg">Derece (0-360)</param>
    [HttpGet("wind-direction")]
    public async Task<IActionResult> GetWindDirectionText(
        [FromQuery] int? deg,
        CancellationToken ct)
    {
        if (!deg.HasValue)
        {
            return BadRequest(new
            {
                error = "deg parametresi gerekli",
                example = "/api/functions/wind-direction?deg=45"
            });
        }

        if (deg < 0 || deg > 360)
        {
            return BadRequest(new
            {
                error = "deg 0-360 arasında olmalı"
            });
        }

        try
        {
            var result = await _funcService.GetWindDirectionTextAsync(deg, ct);

            return Ok(new
            {
                function = "fn_wind_dir_text",
                inputs = new
                {
                    wind_dir_deg = deg
                },
                result = new
                {
                    wind_dir_text = result,
                    directions = new
                    {
                        N = "0-22, 338-360",
                        NE = "23-67",
                        E = "68-112",
                        SE = "113-157",
                        S = "158-202",
                        SW = "203-247",
                        W = "248-292",
                        NW = "293-337"
                    }
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                error = "Function execution failed",
                message = ex.Message
            });
        }
    }

    /// <summary>
    /// POST /api/functions/weather-with-calculations
    /// Her iki fonksiyonu birlikte kullanır
    /// Hava durumu verisi alır, hissedilen sıcaklık ve rüzgar yönü hesaplar
    /// </summary>
    [HttpPost("weather-with-calculations")]
    public async Task<IActionResult> GetWeatherWithCalculations(
        [FromBody] WeatherInputDto input,
        CancellationToken ct)
    {
        try
        {
            var result = await _funcService.GetWeatherWithCalculationsAsync(
                input.temperature_c,
                input.humidity_pct,
                input.wind_speed_kmh,
                input.wind_dir_deg,
                ct
            );

            return Ok(new
            {
                functions_used = new[] { "fn_feels_like", "fn_wind_dir_text" },
                inputs = input,
                results = result
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                error = "Functions execution failed",
                message = ex.Message
            });
        }
    }

    // DTO
    public record WeatherInputDto(
        decimal? temperature_c,
        int? humidity_pct,
        decimal? wind_speed_kmh,
        int? wind_dir_deg
    );
}
