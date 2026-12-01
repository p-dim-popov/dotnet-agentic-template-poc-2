using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Platform.Kernel;

public static class ModuleHostExtensions
{
    /// <summary>
    /// Finds the modules among the projects that <paramref name="root"/> references and registers them,
    /// sorted by tier and then by name.
    /// </summary>
    public static ModuleCatalog AddModules(this IHostApplicationBuilder builder, Assembly root)
    {
        var catalog = ModuleCatalog.Discover(root);
        builder.Properties[typeof(ModuleCatalog)] = catalog;
        builder.Services.AddSingleton(catalog);

        // Time comes from the built-in TimeProvider. There is no IClock.
        builder.Services.TryAddSingleton(TimeProvider.System);

        foreach (var module in catalog.Modules)
        {
            module.Module.Register(builder);
        }

        return catalog;
    }

    /// <summary>The modules of this host. A module reads it inside <c>Register</c>.</summary>
    public static ModuleCatalog Modules(this IHostApplicationBuilder builder) =>
        builder.Properties.TryGetValue(typeof(ModuleCatalog), out var catalog)
            ? (ModuleCatalog)catalog
            : throw new InvalidOperationException("Call AddModules before reading the module catalog.");
}
