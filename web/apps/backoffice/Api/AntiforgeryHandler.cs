namespace Backoffice.Web.Api;

/// <summary>
/// Adds the antiforgery header to every mutating request of the API client.
/// It is added here once, so no screen has to remember it.
/// </summary>
internal sealed class AntiforgeryHandler(AntiforgeryCookie cookie) : DelegatingHandler
{
    private const string HeaderName = "X-XSRF-TOKEN";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (IsMutating(request.Method) && await cookie.ReadAsync(cancellationToken) is { Length: > 0 } value)
        {
            request.Headers.TryAddWithoutValidation(HeaderName, value);
        }

        return await base.SendAsync(request, cancellationToken);
    }

    private static bool IsMutating(HttpMethod method) =>
        method != HttpMethod.Get && method != HttpMethod.Head && method != HttpMethod.Options;
}
