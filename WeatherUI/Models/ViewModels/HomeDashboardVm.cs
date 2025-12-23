using WeatherUI.Models.Dtos;

namespace WeatherUI.Models.ViewModels;

/// <summary>
/// Ana sayfada 2 ayrı veriyi birlikte göstermek için tek model:
/// - 3 günlük forecast (Next3DaysResponseDto)
/// - Son 3 gün observations (liste)
/// </summary>
public sealed class HomeDashboardVm
{
    /// <summary>3 günlük tahmin blok modeli</summary>
    public Next3DaysResponseDto Next3Days { get; set; } = new();

    /// <summary>Son 3 gün observation kayıtları (saatlik)</summary>
    public List<ObservationDto> Last3DaysObservations { get; set; } = new();

    /// <summary>İstersen view’de göstermek için</summary>
    public ulong LocationId => Next3Days?.location_id ?? 0;
}
