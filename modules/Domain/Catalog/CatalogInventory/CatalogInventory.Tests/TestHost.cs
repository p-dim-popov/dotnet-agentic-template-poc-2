using System.Reflection;
using Platform.Testing;

[assembly: AssemblyFixture(typeof(CatalogInventory.Tests.TestHost))]

namespace CatalogInventory.Tests;

public sealed class TestHost : ModuleTestHost
{
    protected override Assembly TestAssembly => typeof(TestHost).Assembly;
}
