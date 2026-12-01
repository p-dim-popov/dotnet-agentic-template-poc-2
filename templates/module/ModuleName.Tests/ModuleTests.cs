using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ModuleName.Persistence;

namespace ModuleName.Tests;

public sealed class ModuleTests(TestHost host)
{
    [Fact]
    public async Task The_module_starts_and_its_migrations_are_complete()
    {
        await host.InScope(services =>
        {
            Assert.False(services.GetRequiredService<ModuleNameDbContext>().Database.HasPendingModelChanges());
            return Task.CompletedTask;
        });
    }
}
