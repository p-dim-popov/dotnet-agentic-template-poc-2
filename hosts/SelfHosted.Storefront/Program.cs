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
    /// <summary>The self-hosted Storefront host. Visible to the host tests.</summary>
    public partial class Program;
}
