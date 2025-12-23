using Microsoft.AspNetCore.Mvc;
using WeatherUI.Services;

namespace WeatherUI.ViewComponents
{
    /// <summary>
    /// Admin kullanıcı giriş yaptıysa, son kayıt olan kullanıcıları yan panelde gösterir.
    /// </summary>
    public sealed class RecentUsersViewComponent : ViewComponent
    {
        private readonly CoreApiAdminClient _adminClient;

        public RecentUsersViewComponent(CoreApiAdminClient adminClient)
        {
            _adminClient = adminClient;
        }

        public async Task<IViewComponentResult> InvokeAsync(int take = 3)
        {
            if (!(User?.Identity?.IsAuthenticated ?? false) || !User.IsInRole("admin"))
                return View("Empty");

            var users = await _adminClient.GetRecentUsersAsync(take, HttpContext.RequestAborted);
            return View("Default", users);
        }
    }
}
