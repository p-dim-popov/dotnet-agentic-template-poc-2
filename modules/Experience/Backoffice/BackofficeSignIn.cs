using Accounts.Contracts;
using BackofficeUsers.Contracts;
using Integration.Identity;
using Wolverine;

namespace Backoffice;

/// <summary>
/// Completes a sign-in to the Backoffice app, before the session starts. Accounts maps the proven identity to
/// our user id. Then BackofficeUsers keeps the person's user record, so the first request already finds it.
/// </summary>
internal sealed class BackofficeSignIn(IMessageBus bus) : IAppSignIn
{
    public async Task<Guid> SignInAsync(ExternalIdentity identity, CancellationToken cancellationToken)
    {
        var userId = await bus.InvokeAsync<Guid>(new RecordSignIn(identity.Provider, identity.Subject), cancellationToken);
        await bus.InvokeAsync(
            new RegisterBackofficeUser(userId, identity.Email, identity.EmailVerified, identity.DisplayName), cancellationToken);

        return userId;
    }
}
