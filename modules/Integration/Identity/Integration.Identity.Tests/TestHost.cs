using System.Reflection;
using Platform.Testing;

[assembly: AssemblyFixture(typeof(Integration.Identity.Tests.TestHost))]

// A test project that tracks messages runs its test classes one at a time.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace Integration.Identity.Tests;

public sealed class TestHost : ModuleTestHost
{
    protected override Assembly TestAssembly => typeof(TestHost).Assembly;
}
