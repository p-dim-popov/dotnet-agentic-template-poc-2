using Platform.Http;
using Platform.Kernel;
using Platform.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddModules(typeof(Program).Assembly);

var app = builder.Build();

// A self-hosted image applies its own migrations at startup, because the customer chooses when to upgrade.
await app.MigrateModulesAsync();

app.MapModules();
app.Run();

namespace SelfHosted.Storefront
{
    /// <summary>Names this host's assembly for the host tests.</summary>
    public sealed class SelfHostedStorefrontHost;
}
