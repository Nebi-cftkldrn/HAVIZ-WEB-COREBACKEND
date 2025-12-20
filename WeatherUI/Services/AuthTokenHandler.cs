using System.Net.Http.Headers;
using Microsoft.AspNetCore.Http;

namespace WeatherUI.Services;

public class AuthTokenHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _http;

    public AuthTokenHandler(IHttpContextAccessor http)
    {
        _http = http;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var user = _http.HttpContext?.User;

        // Token claim adı projede farklı olabilir diye birkaç olası adı kontrol ediyoruz.
        var token =
            user?.FindFirst("access_token")?.Value ??
            user?.FindFirst("token")?.Value ??
            user?.FindFirst("jwt")?.Value ??
            user?.FindFirst("core_api_token")?.Value;

        token = token?.Trim();

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
