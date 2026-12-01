using System.Reflection;
using Microsoft.Extensions.DependencyModel;

namespace Platform.Kernel;

public sealed record ModuleInfo(string Name, Tier Tier, Assembly Assembly, IModule Module)
{
    public string ShortName => ModuleName.Short(Name);
}

/// <summary>The modules of one host, sorted by tier and then by name.</summary>
public sealed class ModuleCatalog
{
    private ModuleCatalog(IReadOnlyList<ModuleInfo> modules, IReadOnlyList<Assembly> assemblies)
    {
        Modules = modules;
        Assemblies = assemblies;
    }

    public IReadOnlyList<ModuleInfo> Modules { get; }

    /// <summary>Every project of every module, Contracts and layer projects included.</summary>
    public IReadOnlyList<Assembly> Assemblies { get; }

    public IEnumerable<ModuleInfo> InTier(Tier tier) => Modules.Where(module => module.Tier == tier);

    /// <summary>Finds the modules among the projects that <paramref name="root"/> references, by the tier attribute.</summary>
    public static ModuleCatalog Discover(Assembly root)
    {
        var context = DependencyContext.Load(root)
            ?? throw new InvalidOperationException($"{root.GetName().Name} has no deps.json file.");

        var assemblies = context.RuntimeLibraries
            .Where(library => library.Type == "project")
            .Select(library => Assembly.Load(new AssemblyName(library.Name)))
            .Where(assembly => assembly.GetCustomAttribute<ModuleTierAttribute>() is not null)
            .OrderBy(assembly => assembly.GetName().Name, StringComparer.Ordinal)
            .ToList();

        var modules = assemblies
            .SelectMany(assembly => assembly.GetTypes()
                .Where(type => type is { IsClass: true, IsAbstract: false } && typeof(IModule).IsAssignableFrom(type))
                .Select(type => new ModuleInfo(
                    assembly.GetName().Name!,
                    assembly.GetCustomAttribute<ModuleTierAttribute>()!.Tier,
                    assembly,
                    (IModule)Activator.CreateInstance(type, nonPublic: true)!)))
            .OrderBy(module => module.Tier)
            .ThenBy(module => module.Name, StringComparer.Ordinal)
            .ToList();

        return new ModuleCatalog(modules, assemblies);
    }
}
