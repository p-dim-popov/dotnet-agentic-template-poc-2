using Accounts.Contracts;
using StorefrontUsers.Contracts;
using Integration.Identity;
using Wolverine;

namespace Storefront;

/// <summary>
/// Completes a sign-in to the Storefront app, before the session starts. Accounts maps the proven identity to
/// our user id. Then StorefrontUsers keeps the person's user record, so the first request already finds it.
/// </summary>
internal sealed class StorefrontSignIn(IMessageBus bus) : IAppSignIn
{
    public async Task<Guid> SignInAsync(ExternalIdentity identity, CancellationToken cancellationToken)
    {
        var userId = await bus.InvokeAsync<Guid>(new RecordSignIn(identity.Provider, identity.Subject), cancellationToken);
        await bus.InvokeAsync(
            new RegisterStorefrontUser(userId, identity.Email, identity.EmailVerified, identity.DisplayName), cancellationToken);

        return userId;
    }
}
