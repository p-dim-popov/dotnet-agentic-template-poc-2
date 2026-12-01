using ModuleName.Contracts;
using Platform.Kernel;
using Wolverine.Tracking;

namespace ModuleName.Tests;

public sealed class FeatureNameTests(TestHost host)
{
    [Fact]
    public async Task The_command_succeeds()
    {
        var (_, result) = await host.Host.InvokeMessageAndWaitAsync<Result>(new FeatureName(Guid.CreateVersion7()));

        Assert.True(result!.IsSuccess);
    }
}
