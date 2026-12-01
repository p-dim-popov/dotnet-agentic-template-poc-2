using System.Reflection;
using Platform.Kernel;

namespace Architecture.Tests;

/// <summary>
/// What the tests look at: every host under <c>hosts/</c>, and every module those hosts reference.
/// Modules are found by the tier attribute, so no test names a module.
/// </summary>
internal static class Modules
{
    public static readonly string RepositoryRoot = FindRepositoryRoot();

    /// <summary>The hosts, found as the project folders under <c>hosts/</c>.</summary>
    public static readonly IReadOnlyList<Assembly> Hosts =
    [
        .. Directory.GetFiles(Path.Combine(RepositoryRoot, "hosts"), "*.csproj", SearchOption.AllDirectories)
            .Select(project => Assembly.Load(Path.GetFileNameWithoutExtension(project)))
            .OrderBy(assembly => assembly.GetName().Name, StringComparer.Ordinal),
    ];

    public static readonly IReadOnlyDictionary<Assembly, ModuleCatalog> Catalogs =
        Hosts.ToDictionary(host => host, ModuleCatalog.Discover);

    /// <summary>Every project of every module in any host.</summary>
    public static readonly IReadOnlyList<Assembly> Assemblies =
    [
        .. Catalogs.Values.SelectMany(catalog => catalog.Assemblies).Distinct()
            .OrderBy(assembly => assembly.GetName().Name, StringComparer.Ordinal),
    ];

    /// <summary>The same assemblies, loaded by ArchUnitNET for rules about type dependencies.</summary>
    public static readonly ArchUnitNET.Domain.Architecture Types =
        new ArchUnitNET.Loader.ArchLoader().LoadAssemblies([.. Assemblies]).Build();

    public static Tier TierOf(Assembly assembly) => assembly.GetCustomAttribute<ModuleTierAttribute>()!.Tier;

    public static string NameOf(Assembly assembly) => assembly.GetName().Name!;

    public static bool IsContracts(Assembly assembly) => NameOf(assembly).EndsWith(".Contracts", StringComparison.Ordinal);

    /// <summary>The module projects that this assembly uses, read from its compiled references.</summary>
    public static IEnumerable<Assembly> ReferencesOf(Assembly assembly)
    {
        var names = assembly.GetReferencedAssemblies().Select(reference => reference.Name).ToHashSet();
        return Assemblies.Where(candidate => names.Contains(NameOf(candidate)));
    }

    public static IEnumerable<Type> EntitiesIn(Assembly assembly) => assembly.GetTypes()
        .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(Entity)));

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "App.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("App.slnx was not found above the test output.");
    }
}
