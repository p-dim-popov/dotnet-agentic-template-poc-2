using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wolverine;

namespace Hosts.Tests;

/// <summary>Starts one host in the test process, with the settings the AppHost would give it.</summary>
public sealed class HostFactory<THost>(IReadOnlyDictionary<string, string?> settings) : WebApplicationFactory<THost>
    where THost : class
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);

        // UseSetting, because the modules read the configuration while they register.
        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }

        // One node, so no leader election.
        builder.ConfigureTestServices(services => services.UseWolverineSoloMode());
    }

    /// <summary>A client that talks to one app by its hostname, keeps cookies and does not follow redirects.</summary>
    public HttpClient ClientFor(string host) => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri($"https://{host}"),
        AllowAutoRedirect = false,
        HandleCookies = true,
    });
}
