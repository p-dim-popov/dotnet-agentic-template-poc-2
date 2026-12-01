using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Platform.Kernel;
using Platform.Persistence;

var builder = Host.CreateApplicationBuilder(args);

foreach (var module in ModuleCatalog.Discover(typeof(Program).Assembly).Modules)
{
    module.Module.Register(builder);
}

using var host = builder.Build();

// dotnet ef builds the host to read a module's model and stops before this line.
await using var scope = host.Services.CreateAsyncScope();
await scope.ServiceProvider.GetRequiredService<ModuleMigrator>().MigrateAsync();
