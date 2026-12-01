using Platform.Persistence;
using Wolverine.Persistence.Durability;

namespace Platform.Messaging;

/// <summary>
/// Creates or updates Wolverine's tables as part of the module migrations.
/// Only the migration worker, a self-hosted host at startup and the test fixture run migrations.
/// </summary>
internal sealed class MessageStoreMigration(IMessageStore store) : IStoreMigration
{
    public Task MigrateAsync(CancellationToken cancellationToken) => store.Admin.MigrateAsync();
}
