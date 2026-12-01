using System.Globalization;
using System.Reflection;
using EFCore.NamingConventions.Internal;
using Platform.Kernel;

namespace Platform.Persistence;

/// <summary>Every module keeps its tables in a schema named after the module, in snake_case.</summary>
public static class ModuleSchema
{
    public const string HistoryTable = "__ef_migrations_history";

    private static readonly SnakeCaseNameRewriter Rewriter = new(CultureInfo.InvariantCulture);

    public static string Of(Assembly assembly) => SnakeCase(ModuleName.ShortOf(assembly));

    public static string Of(Type contextType) => Of(contextType.Assembly);

    internal static string SnakeCase(string name) => Rewriter.RewriteName(name);
}
