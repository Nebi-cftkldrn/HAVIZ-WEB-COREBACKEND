using Microsoft.EntityFrameworkCore;
using WeatherCoreApi.Data;
using MySqlConnector;

namespace WeatherCoreApi.Services;

/// <summary>
/// Kullanıcı Tanımlı Fonksiyon (UDF) çağrıları için servis
/// Proje gereksinimleri: En az 2 kullanıcı tanımlı fonksiyon (10 puan)
/// </summary>
public class UserDefinedFunctionService
{
    private readonly AppDbContext _db;

    public UserDefinedFunctionService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// FUNCTION 1: fn_feels_like
    /// Hissedilen sıcaklığı hesaplar (sıcaklık, nem, rüzgar hızına göre)
    /// Formula: temp_c - ((100 - humidity_pct) / 5) - (wind_speed_kmh / 10)
    /// </summary>
    public async Task<decimal?> CalculateFeelsLikeAsync(
        decimal? temperatureC,
        int? humidityPct,
        decimal? windSpeedKmh,
        CancellationToken ct = default)
    {
        if (!temperatureC.HasValue || !humidityPct.HasValue || !windSpeedKmh.HasValue)
            return null;

        var sql = "SELECT fn_feels_like(@temp, @humidity, @wind) AS result";

        var tempParam = new MySqlParameter("@temp", temperatureC.Value);
        var humParam = new MySqlParameter("@humidity", humidityPct.Value);
        var windParam = new MySqlParameter("@wind", windSpeedKmh.Value);

        var connection = _db.Database.GetDbConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(tempParam);
        command.Parameters.Add(humParam);
        command.Parameters.Add(windParam);

        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync(ct);

        var result = await command.ExecuteScalarAsync(ct);

        return result != null && result != DBNull.Value
            ? Convert.ToDecimal(result)
            : null;
    }

    /// <summary>
    /// FUNCTION 2: fn_wind_dir_text
    /// Rüzgar yönünü derece cinsinden metin olarak döndürür
    /// Örnek: 45° -> "NE", 180° -> "S", 270° -> "W"
    /// </summary>
    public async Task<string?> GetWindDirectionTextAsync(
        int? windDirDeg,
        CancellationToken ct = default)
    {
        if (!windDirDeg.HasValue)
            return null;

        var sql = "SELECT fn_wind_dir_text(@deg) AS result";

        var degParam = new MySqlParameter("@deg", windDirDeg.Value);

        var connection = _db.Database.GetDbConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(degParam);

        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync(ct);

        var result = await command.ExecuteScalarAsync(ct);

        return result?.ToString();
    }

    /// <summary>
    /// Hava durumu verisi ile birlikte hissedilen sıcaklık ve rüzgar yönü hesaplama
    /// İki fonksiyonu birlikte kullanır
    /// </summary>
    public async Task<WeatherWithCalculationsDto> GetWeatherWithCalculationsAsync(
        decimal? temperatureC,
        int? humidityPct,
        decimal? windSpeedKmh,
        int? windDirDeg,
        CancellationToken ct = default)
    {
        var feelsLikeTask = CalculateFeelsLikeAsync(temperatureC, humidityPct, windSpeedKmh, ct);
        var windDirTextTask = GetWindDirectionTextAsync(windDirDeg, ct);

        await Task.WhenAll(feelsLikeTask, windDirTextTask);

        return new WeatherWithCalculationsDto
        {
            temperature_c = temperatureC,
            humidity_pct = humidityPct,
            wind_speed_kmh = windSpeedKmh,
            wind_dir_deg = windDirDeg,
            feels_like_c = await feelsLikeTask,
            wind_dir_text = await windDirTextTask
        };
    }

    public class WeatherWithCalculationsDto
    {
        public decimal? temperature_c { get; set; }
        public int? humidity_pct { get; set; }
        public decimal? wind_speed_kmh { get; set; }
        public int? wind_dir_deg { get; set; }
        public decimal? feels_like_c { get; set; }
        public string? wind_dir_text { get; set; }
    }
}
