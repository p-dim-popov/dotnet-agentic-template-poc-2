using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Platform.Kernel;
using Platform.Persistence;

// Applies every module's migrations in dependency order, then stops.
// In the cloud stack this runs once per deploy, before any host instance starts.
var builder = Host.CreateApplicationBuilder(args);
// The worker references the cloud host and nothing else, so its own references are exactly that host's modules.
builder.AddModules(System.Reflection.Assembly.GetExecutingAssembly());

using var host = builder.Build();

// dotnet-ef builds the host to read a module's model and stops before this line.
await using var scope = host.Services.CreateAsyncScope();
var migrator = scope.ServiceProvider.GetRequiredService<ModuleMigrator>();
await migrator.MigrateAsync();

if (builder.Configuration.GetValue("DemoData", builder.Environment.IsDevelopment()))
{
    await migrator.SeedDemoDataAsync();
}
