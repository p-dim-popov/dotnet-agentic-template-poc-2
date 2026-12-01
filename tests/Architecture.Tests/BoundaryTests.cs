using System.Reflection;
using System.Text.RegularExpressions;
using ArchUnitNET.Domain.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Platform.Kernel;
using Platform.Persistence;

namespace Architecture.Tests;

/// <summary>
/// The boundaries that project references cannot express. Each test checks code. None reads prose.
/// </summary>
public sealed partial class BoundaryTests
{
    [Fact]
    public void No_module_depends_on_a_module_in_a_higher_tier()
    {
        var tierOf = Modules.Assemblies.ToDictionary(Modules.NameOf, Modules.TierOf);

        var violations =
            from type in Modules.Types.Types
            where tierOf.ContainsKey(type.Assembly.Name) && !IsGenerated(type.Namespace.FullName)
            from dependency in type.GetTypeDependencies()
            where tierOf.ContainsKey(dependency.Assembly.Name) && !IsGenerated(dependency.Namespace.FullName)
            where tierOf[dependency.Assembly.Name] > tierOf[type.Assembly.Name]
            select $"{type.FullName} ({tierOf[type.Assembly.Name]}) uses {dependency.FullName} ({tierOf[dependency.Assembly.Name]})";

        Assert.Empty(violations.Distinct());
    }

    [Fact]
    public void Every_project_under_modules_carries_the_tier_attribute()
    {
        var missing = Directory
            .GetFiles(Path.Combine(Modules.RepositoryRoot, "modules"), "*.csproj", SearchOption.AllDirectories)
            .Where(project => !Path.GetFileNameWithoutExtension(project).EndsWith(".Tests", StringComparison.Ordinal))
            .Where(project => !SourceFilesOf(project).Any(file => TierAttribute().IsMatch(File.ReadAllText(file))))
            .Select(project => Path.GetRelativePath(Modules.RepositoryRoot, project));

        Assert.Empty(missing);
    }

    [Fact]
    public void A_module_with_internal_entities_is_referenced_only_through_its_contracts()
    {
        // A module isolates its data by keeping its entities internal. Nobody else may then use its other projects.
        var isolated = Modules.Assemblies
            .Where(assembly => !Modules.IsContracts(assembly))
            .Where(assembly => Modules.EntitiesIn(assembly).Any() && Modules.EntitiesIn(assembly).All(entity => !entity.IsPublic))
            .ToList();

        var violations =
            from assembly in Modules.Assemblies
            from reference in Modules.ReferencesOf(assembly)
            where isolated.Contains(reference) && ModuleName.Of(reference) != ModuleName.Of(assembly)
            select $"{Modules.NameOf(assembly)} references {Modules.NameOf(reference)}, which keeps its data isolated";

        Assert.Empty(violations);
    }

    [Fact]
    public void Contracts_projects_contain_only_records_and_interfaces()
    {
        var violations = Modules.Assemblies
            .Where(Modules.IsContracts)
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.Namespace is not null && !type.IsNested && !IsGenerated(type.Namespace))
            .Where(type => !type.IsInterface && !IsRecord(type))
            .Select(type => type.FullName);

        Assert.Empty(violations);
    }

    [Fact]
    public void No_public_entity_exposes_a_public_setter_or_a_public_state_changing_method()
    {
        var violations =
            from assembly in Modules.Assemblies
            from entity in Modules.EntitiesIn(assembly).Where(entity => entity.IsPublic)
            from member in PublicWritesOf(entity)
            select $"{entity.FullName}.{member}";

        Assert.Empty(violations);
    }

    [Fact]
    public void Every_entity_maps_to_the_schema_of_its_own_module()
    {
        var contexts = Modules.Assemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => !type.IsAbstract && type.IsAssignableTo(typeof(ModuleDbContext)))
            .ToList();

        var schemaOfModule = contexts.ToDictionary(
            context => ModuleName.Of(context.Assembly), context => ModuleSchema.Of(context));

        // In its own context, in every context that hosts it as a guest, and in the read-only context.
        var models = contexts
            .Select(contextType => (Name: contextType.Name, Model: ModelOf(contextType)))
            .Append((Name: nameof(ReadDbContext), Model: ReadModelOf(contexts)));

        var violations =
            from context in models
            from entityType in context.Model.GetEntityTypes()
            let module = ModuleName.Of(entityType.ClrType.Assembly)
            where schemaOfModule.ContainsKey(module)
            where entityType.GetSchema() != schemaOfModule[module]
            select $"{entityType.ClrType.FullName} maps to schema '{entityType.GetSchema()}' in {context.Name}";

        Assert.NotEmpty(contexts);
        Assert.Empty(violations);
    }

    [Fact]
    public void A_level_3_domain_project_does_not_reference_ef_core()
    {
        var violations =
            from assembly in Modules.Assemblies
            where Modules.NameOf(assembly).EndsWith(".Domain", StringComparison.Ordinal)
            from reference in assembly.GetReferencedAssemblies()
            where reference.Name!.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
                || reference.Name.StartsWith("Npgsql", StringComparison.Ordinal)
            select $"{Modules.NameOf(assembly)} references {reference.Name}";

        Assert.Empty(violations);
    }

    [Fact]
    public void An_experience_module_has_no_database_context()
    {
        var violations = Modules.Assemblies
            .Where(assembly => Modules.TierOf(assembly) == Tier.Experience)
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.IsAssignableTo(typeof(DbContext)))
            .Select(type => type.FullName);

        Assert.Empty(violations);
    }

    [Fact]
    public void Apps_do_not_reference_each_other()
    {
        var violations =
            from app in Modules.Assemblies
            where Modules.TierOf(app) == Tier.Experience
            from reference in Modules.ReferencesOf(app)
            where Modules.TierOf(reference) == Tier.Experience
            select $"{Modules.NameOf(app)} references {Modules.NameOf(reference)}";

        Assert.Empty(violations);
    }

    [Fact]
    public void A_host_references_every_module_its_apps_use()
    {
        // An app that references a module's Contracts sends it commands, so the module itself must be in the host.
        var violations =
            from host in Modules.Hosts
            let catalog = Modules.Catalogs[host]
            let shipped = catalog.Modules.Select(module => module.Name).ToHashSet()
            from app in catalog.InTier(Tier.Experience)
            from reference in Modules.ReferencesOf(app.Assembly).Where(Modules.IsContracts)
            where !shipped.Contains(ModuleName.Of(reference))
            select $"{Modules.NameOf(host)} ships {app.Name} without module {ModuleName.Of(reference)}";

        Assert.NotEmpty(Modules.Hosts);
        Assert.Empty(violations);
    }

    /// <summary>Wolverine's source generator adds one type per assembly. It is not ours to judge.</summary>
    private static bool IsGenerated(string @namespace) => @namespace.StartsWith("JasperFx.Generated", StringComparison.Ordinal);

    private static IEnumerable<string> SourceFilesOf(string project) => Directory
        .GetFiles(Path.GetDirectoryName(project)!, "*.cs", SearchOption.AllDirectories)
        .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
            && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

    private static bool IsRecord(Type type) => type.GetMethod("<Clone>$") is not null
        || (type.IsValueType && type.GetMethod("PrintMembers", BindingFlags.NonPublic | BindingFlags.Instance) is not null);

    /// <summary>
    /// A public setter, or a public method that is not a property getter and not inherited from object.
    /// An entity's own module changes it through internal members.
    /// </summary>
    private static IEnumerable<string> PublicWritesOf(Type entity)
    {
        const BindingFlags Declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        foreach (var property in entity.GetProperties(Declared))
        {
            if (property.SetMethod is { IsPublic: true })
            {
                yield return $"{property.Name} (public setter)";
            }
        }

        foreach (var method in entity.GetMethods(Declared))
        {
            if (!method.IsSpecialName && method.GetBaseDefinition().DeclaringType != typeof(object))
            {
                yield return $"{method.Name}() (public method)";
            }
        }
    }

    private static IModel ModelOf(Type contextType)
    {
        var options = (DbContextOptionsBuilder)Activator.CreateInstance(
            typeof(DbContextOptionsBuilder<>).MakeGenericType(contextType))!;
        options.UseModuleDatabase(contextType, "Host=unused");

        using var context = (DbContext)Activator.CreateInstance(contextType, options.Options)!;
        return context.GetService<IDesignTimeModel>().Model;
    }

    private static IModel ReadModelOf(IEnumerable<Type> contextTypes)
    {
        var options = new DbContextOptionsBuilder<ReadDbContext>()
            .UseNpgsql("Host=unused")
            .UseSnakeCaseNamingConvention()
            .Options;

        using var context = new ReadDbContext(options, contextTypes.Select(type => new ModuleContext(type)));
        return context.GetService<IDesignTimeModel>().Model;
    }

    [GeneratedRegex(@"\[assembly:\s*(Platform\.Kernel\.)?ModuleTier\(")]
    private static partial Regex TierAttribute();
}
