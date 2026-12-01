using Integration.Identity.Contracts;
using Integration.Identity.Domain;
using Integration.Identity.Persistence;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace Integration.Identity.Features;

public static class RecordSignInHandler
{
    public static async Task<Guid> Handle(
        RecordSignIn command, IdentityDbContext db, TimeProvider time, IMessageBus bus, CancellationToken cancellationToken)
    {
        var account = await db.Accounts.SingleOrDefaultAsync(
            candidate => candidate.Provider == command.Provider && candidate.Subject == command.Subject,
            cancellationToken);

        if (account is null)
        {
            account = new Account(command.Provider, command.Subject, time.GetUtcNow());
            db.Accounts.Add(account);
        }

        await bus.PublishAsync(new UserSignedIn(account.Id, command.App, command.Email, command.DisplayName));

        return account.Id;
    }
}
