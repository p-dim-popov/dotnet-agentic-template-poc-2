using Accounts.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Accounts.Commands;

public static class RecordSignInHandler
{
    public static async Task<Guid> Handle(
        RecordSignIn command, AccountsDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var account = await db.Accounts.SingleOrDefaultAsync(
            candidate => candidate.Provider == command.Provider && candidate.Subject == command.Subject,
            cancellationToken);

        if (account is null)
        {
            account = new Account(command.Provider, command.Subject, time.GetUtcNow());
            db.Accounts.Add(account);
        }

        return account.Id;
    }
}
