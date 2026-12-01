using ModuleName.Contracts;
using ModuleName.Persistence;
using Platform.Kernel;

namespace ModuleName.Features;

public static class FeatureNameHandler
{
    // Wolverine saves the changes and stores published events in one transaction. Do not call SaveChangesAsync.
    public static Task<Result> Handle(FeatureName command, ModuleNameDbContext db, CancellationToken cancellationToken) =>
        Task.FromResult(Result.Success());
}
