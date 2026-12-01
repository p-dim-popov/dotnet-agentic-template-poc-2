using Integration.Identity.Contracts;
using Integration.Identity.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wolverine.Tracking;

namespace Integration.Identity.Tests;

public sealed class RecordSignInTests(TestHost host)
{
    [Fact]
    public async Task The_first_sign_in_creates_the_root_account()
    {
        var command = new RecordSignIn("oidc", "subject-1", "Backoffice", "ada@example.com", "Ada");

        var (session, userId) = await host.Host.InvokeMessageAndWaitAsync<Guid>(command);

        var signedIn = session.NoRoutes.SingleMessage<UserSignedIn>();
        Assert.Equal(userId, signedIn.UserId);
        Assert.Equal("Backoffice", signedIn.App);

        var account = await host.InScope(services => services.GetRequiredService<IdentityDbContext>().Accounts
            .SingleAsync(candidate => candidate.Id == userId, TestContext.Current.CancellationToken));
        Assert.Equal("subject-1", account.Subject);
    }

    [Fact]
    public async Task One_person_keeps_one_user_id_in_every_app()
    {
        var (_, backoffice) = await host.Host.InvokeMessageAndWaitAsync<Guid>(
            new RecordSignIn("oidc", "subject-2", "Backoffice", null, null));
        var (_, storefront) = await host.Host.InvokeMessageAndWaitAsync<Guid>(
            new RecordSignIn("oidc", "subject-2", "Storefront", null, null));

        Assert.Equal(backoffice, storefront);
    }

    [Fact]
    public async Task The_same_subject_at_another_provider_is_another_person()
    {
        var (_, first) = await host.Host.InvokeMessageAndWaitAsync<Guid>(
            new RecordSignIn("oidc", "subject-3", "Backoffice", null, null));
        var (_, second) = await host.Host.InvokeMessageAndWaitAsync<Guid>(
            new RecordSignIn("customer-idp", "subject-3", "Backoffice", null, null));

        Assert.NotEqual(first, second);
    }
}
