using System.Reflection;

namespace Platform.Kernel;

/// <summary>
/// A module's name is the assembly name of its main project.
/// Its other projects add one suffix: Orders.Contracts, Orders.Domain, Orders.Tests.
/// </summary>
public static class ModuleName
{
    private static readonly string[] ProjectKinds =
        [".Contracts", ".Domain", ".Application", ".Infrastructure", ".Tests", ".UI"];

    public static string Of(Assembly assembly) => Of(assembly.GetName().Name!);

    public static string Of(string assemblyName)
    {
        foreach (var kind in ProjectKinds)
        {
            if (assemblyName.EndsWith(kind, StringComparison.Ordinal))
            {
                return assemblyName[..^kind.Length];
            }
        }

        return assemblyName;
    }

    /// <summary>The name without the tier prefix: Integration.Identity gives Identity.</summary>
    public static string Short(string moduleName) => moduleName[(moduleName.LastIndexOf('.') + 1)..];

    public static string ShortOf(Assembly assembly) => Short(Of(assembly));
}
