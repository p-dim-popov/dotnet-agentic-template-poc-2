using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Platform.Kernel;

namespace Platform.Persistence;

/// <summary>Maps an entity outside its owner's context with the owner's rules.</summary>
internal static class ModuleMapping
{
    /// <summary>
    /// Maps each entity that another module owns as a guest. An entity becomes part of a model
    /// when a navigation points at it, so the loop runs until no new guest shows up.
    /// </summary>
    public static void MapGuests(ModelBuilder modelBuilder, Type? hostContextType)
    {
        // The read-only context has no module of its own, so every entity is a guest there.
        var hostModule = hostContextType is null ? null : ModuleName.Of(hostContextType.Assembly);
        var mapped = new HashSet<Type>();

        while (true)
        {
            var guests = modelBuilder.Model.GetEntityTypes()
                .Where(entityType => !entityType.IsOwned() && !entityType.HasSharedClrType)
                .Select(entityType => entityType.ClrType)
                .Where(clrType => IsModuleType(clrType) && ModuleName.Of(clrType.Assembly) != hostModule)
                .Where(mapped.Add)
                .ToList();

            if (guests.Count == 0)
            {
                return;
            }

            foreach (var guest in guests)
            {
                MapAs(modelBuilder, guest, OwnerContextOf(guest), excludeFromMigrations: true);
            }
        }
    }

    /// <summary>Maps one entity with its owner's rules: configuration classes, table name and schema.</summary>
    public static void MapAs(ModelBuilder modelBuilder, Type entity, Type ownerContextType, bool excludeFromMigrations)
    {
        ApplyConfigurations(modelBuilder, ownerContextType.Assembly, configured => configured == entity);

        var builder = modelBuilder.Entity(entity);
        var metadata = (IConventionEntityType)builder.Metadata;

        // The owner's table name comes from its DbSet. A guest has no DbSet here, so read the owner's.
        var tableName = metadata.GetTableNameConfigurationSource() is null or ConfigurationSource.Convention
            && DbSetNameOf(ownerContextType, entity) is { } setName
                ? ModuleSchema.SnakeCase(setName)
                : metadata.GetTableName()!;

        // A configuration class that names the table without a schema means the owner's schema.
        var schema = metadata.GetSchemaConfigurationSource() is ConfigurationSource.Explicit or ConfigurationSource.DataAnnotation
            && builder.Metadata.FindAnnotation(RelationalAnnotationNames.Schema)?.Value is string configured
                ? configured
                : ModuleSchema.Of(ownerContextType);

        builder.ToTable(tableName, schema, table =>
        {
            if (excludeFromMigrations)
            {
                table.ExcludeFromMigrations();
            }
        });

        // A constraint that points at the guest was named before the guest got its table name.
        foreach (var foreignKey in metadata.GetReferencingForeignKeys())
        {
            if (foreignKey.GetConstraintNameConfigurationSource() is null or ConfigurationSource.Convention)
            {
                foreignKey.SetConstraintName(ModuleSchema.SnakeCase(foreignKey.GetDefaultName()!));
            }
        }
    }

    /// <summary>Applies the configuration classes of one assembly, for the entities that pass the filter.</summary>
    public static void ApplyConfigurations(ModelBuilder modelBuilder, Assembly assembly, Func<Type, bool> entityFilter)
    {
        var hasAny = assembly.GetTypes().Any(type => !type.IsAbstract && ConfiguredEntityOf(type) is { } configured
            && entityFilter(configured));

        if (hasAny)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(
                assembly, type => ConfiguredEntityOf(type) is { } configured && entityFilter(configured));
        }
    }

    private static Type? ConfiguredEntityOf(Type configuration) => configuration.GetInterfaces()
        .Where(contract => contract.IsGenericType
            && contract.GetGenericTypeDefinition() == typeof(IEntityTypeConfiguration<>))
        .Select(contract => contract.GenericTypeArguments[0])
        .FirstOrDefault();

    public static IEnumerable<(string Name, Type Entity)> DbSetsOf(Type contextType) =>
        contextType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.PropertyType.IsGenericType
                && property.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>))
            .Select(property => (property.Name, property.PropertyType.GenericTypeArguments[0]));

    private static string? DbSetNameOf(Type contextType, Type entity) =>
        DbSetsOf(contextType).Where(set => set.Entity == entity).Select(set => set.Name).FirstOrDefault();

    private static bool IsModuleType(Type type) => type.Assembly.GetCustomAttribute<ModuleTierAttribute>() is not null;

    /// <summary>
    /// The owner's context sits beside the entity, or in the Infrastructure project of a Level 3 module.
    /// </summary>
    private static Type OwnerContextOf(Type entity)
    {
        var module = ModuleName.Of(entity.Assembly);

        return ContextIn(entity.Assembly)
            ?? ContextIn(TryLoad($"{module}.Infrastructure"))
            ?? throw new InvalidOperationException(
                $"{entity.FullName} belongs to module {module}, but no ModuleDbContext was found in {module} "
                + $"or {module}.Infrastructure. Reference the project that holds the owner's context.");
    }

    private static Type? ContextIn(Assembly? assembly) => assembly?.GetTypes()
        .FirstOrDefault(type => !type.IsAbstract && typeof(ModuleDbContext).IsAssignableFrom(type));

    private static Assembly? TryLoad(string name)
    {
        try
        {
            return Assembly.Load(new AssemblyName(name));
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }
}
