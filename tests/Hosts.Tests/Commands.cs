using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Platform.Kernel;
using Platform.Messaging;
using Wolverine.Runtime.Handlers;

namespace Hosts.Tests;

internal static class Commands
{
    /// <summary>
    /// The commands that the host's apps can send but the host cannot handle.
    /// A host that misses a module shows up here, with no test naming the module.
    /// </summary>
    public static IReadOnlyList<string> WithoutHandler(IServiceProvider services)
    {
        var catalog = services.GetRequiredService<ModuleCatalog>();
        var handlers = services.GetRequiredService<HandlerGraph>();
        var byName = catalog.Assemblies.ToDictionary(assembly => assembly.GetName().Name!);

        return
        [
            .. catalog.InTier(Tier.Experience)
                .SelectMany(app => app.Assembly.GetReferencedAssemblies())
                .Where(reference => reference.Name!.EndsWith(".Contracts", StringComparison.Ordinal))
                .Select(reference => byName.GetValueOrDefault(reference.Name!))
                .OfType<Assembly>()
                .Distinct()
                .SelectMany(contracts => contracts.GetTypes())
                .Where(type => type is { IsClass: true, IsAbstract: false, IsNested: false })
                .Where(type => !type.IsAssignableTo(typeof(IIntegrationEvent)))
                .Where(type => type.Namespace == type.Assembly.GetName().Name)
                .Where(type => IsCommand(type) && !handlers.CanHandle(type))
                .Select(type => type.FullName!),
        ];
    }

    // A record that some app actually constructs is a command. Value records inside a command are not.
    private static bool IsCommand(Type type) =>
        !type.Assembly.GetTypes().Any(other => other != type && other.GetProperties().Any(property =>
            property.PropertyType == type
            || (property.PropertyType.IsGenericType && property.PropertyType.GenericTypeArguments.Contains(type))));
}
