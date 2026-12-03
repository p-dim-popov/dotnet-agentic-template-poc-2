using System.Reflection;
using Microsoft.Extensions.Hosting;
using Platform.Testing;

[assembly: AssemblyFixture(typeof(BackofficeUsers.Tests.TestHost))]

// A test project that tracks messages runs its test classes one at a time.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace BackofficeUsers.Tests;

public sealed class TestHost : ModuleTestHost
{
    public const string FirstAdmin = "first.admin@example.com";

    protected override Assembly TestAssembly => typeof(TestHost).Assembly;

    // Whoever deploys names the first admin in this setting.
    protected override void Configure(IHostApplicationBuilder builder) =>
        builder.Configuration["Backoffice:FirstAdmin"] = FirstAdmin;
}
