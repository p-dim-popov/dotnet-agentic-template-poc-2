using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Platform.Kernel;

namespace Platform.Http;

/// <summary>
/// Each app answers on <c>&lt;app&gt;.&lt;base domain&gt;</c>. The app name is the name of its Experience module.
/// The base domain is one setting, <c>Apps:BaseDomain</c>. An app on a domain of its own lists it under
/// <c>Apps:ExtraHosts:&lt;App&gt;</c>. A host that ships a single app serves it on any hostname.
/// </summary>
public sealed class AppHostnames
{
    private readonly Dictionary<string, string[]> _hosts;

    public AppHostnames(ModuleCatalog catalog, IConfiguration configuration)
    {
        var baseDomain = configuration["Apps:BaseDomain"] ?? "localhost";

        Apps = [.. catalog.InTier(Tier.Experience).Select(module => module.ShortName)];
        _hosts = Apps.ToDictionary(
            app => app,
            app => (string[])
            [
                $"{app.ToLowerInvariant()}.{baseDomain}",
                .. configuration.GetSection($"Apps:ExtraHosts:{app}").Get<string[]>() ?? [],
            ]);
    }

    public IReadOnlyList<string> Apps { get; }

    public bool SingleApp => Apps.Count == 1;

    public IReadOnlyList<string> HostsOf(string app) => _hosts[app];

    /// <summary>The app that a request's hostname selects, if any.</summary>
    public string? AppOf(HostString host) => SingleApp
        ? Apps[0]
        : Apps.FirstOrDefault(app => _hosts[app].Contains(host.Host, StringComparer.OrdinalIgnoreCase));
}
