using Backoffice.Web.Client;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;

namespace Backoffice.Web.Api;

internal static class ApiRegistration
{
    /// <summary>
    /// Registers the generated API client. This is the only place that builds an HttpClient.
    /// App code injects <see cref="BackofficeApi"/> and never sees a URL or the HTTP layer.
    /// </summary>
    public static IServiceCollection AddBackofficeApi(this IServiceCollection services, string baseAddress)
    {
        services.AddSingleton<AntiforgeryCookie>();
        services.AddSingleton(provider =>
        {
            // Same origin: the browser sends the session cookie by itself, so there is no token to attach.
            var antiforgery = new AntiforgeryHandler(provider.GetRequiredService<AntiforgeryCookie>())
            {
                InnerHandler = new HttpClientHandler(),
            };
            var adapter = new HttpClientRequestAdapter(
                new AnonymousAuthenticationProvider(),
                httpClient: new HttpClient(antiforgery))
            {
                BaseUrl = baseAddress.TrimEnd('/'),
            };

            return new BackofficeApi(adapter);
        });

        return services;
    }
}
