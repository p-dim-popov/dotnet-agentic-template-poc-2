namespace Platform.Persistence;

/// <summary>
/// A store outside the module contexts that needs its tables created, such as Wolverine's message store.
/// The module migrator runs every implementation after the module migrations.
/// </summary>
public interface IStoreMigration
{
    Task MigrateAsync(CancellationToken cancellationToken);
}
