using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WeatherUI.Services;

namespace WeatherUI.Controllers;

[Authorize(Roles = "admin")]
public class AdminController : Controller
{
    private readonly CoreApiAdminClient _api;
    public AdminController(CoreApiAdminClient api) => _api = api;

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
}
