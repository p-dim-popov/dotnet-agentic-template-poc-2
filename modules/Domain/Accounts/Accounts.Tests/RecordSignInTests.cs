using Accounts.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wolverine.Tracking;

namespace Accounts.Tests;

public sealed class RecordSignInTests(TestHost host)
{
    [Fact]
    public async Task The_first_sign_in_creates_the_root_account()
    {
        var (_, userId) = await host.Host.InvokeMessageAndWaitAsync<Guid>(new RecordSignIn("oidc", "subject-1"));

        var account = await host.InScope(services => services.GetRequiredService<AccountsDbContext>().Accounts
            .SingleAsync(candidate => candidate.Id == userId, TestContext.Current.CancellationToken));
        Assert.Equal("subject-1", account.Subject);
    }

    [Fact]
    public async Task One_person_keeps_one_user_id_at_every_sign_in()
    {
        var (_, first) = await host.Host.InvokeMessageAndWaitAsync<Guid>(new RecordSignIn("oidc", "subject-2"));
        var (_, second) = await host.Host.InvokeMessageAndWaitAsync<Guid>(new RecordSignIn("oidc", "subject-2"));

        Assert.Equal(first, second);
    }

    [Fact]
    public async Task The_same_subject_at_another_provider_is_another_person()
    {
        var (_, first) = await host.Host.InvokeMessageAndWaitAsync<Guid>(new RecordSignIn("oidc", "subject-3"));
        var (_, second) = await host.Host.InvokeMessageAndWaitAsync<Guid>(new RecordSignIn("customer-idp", "subject-3"));

        Assert.NotEqual(first, second);
    }
}
