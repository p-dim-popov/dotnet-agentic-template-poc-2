namespace Platform.Persistence;

/// <summary>
/// Demo rows of one module. The migration worker runs every implementation in development,
/// owners first. An implementation writes only its own module's tables and is safe to run twice.
/// </summary>
public interface IDemoData
{
    Task SeedAsync(CancellationToken cancellationToken);
}
