using Microsoft.EntityFrameworkCore;
using Platform.Persistence;

namespace ModuleName.Persistence;

/// <summary>Add one DbSet per entity. The table name comes from the DbSet, and the schema from the module name.</summary>
public sealed class ModuleNameDbContext(DbContextOptions<ModuleNameDbContext> options) : ModuleDbContext(options);
