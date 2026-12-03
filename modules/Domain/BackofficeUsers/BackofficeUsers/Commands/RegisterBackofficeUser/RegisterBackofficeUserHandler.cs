using BackofficeUsers.Contracts;

namespace BackofficeUsers.Commands;

/// <summary>
/// Keeps the Backoffice user record of everyone who signs in to the Backoffice app.
/// A new user has no role, so they can do nothing until an admin gives them one.
/// </summary>
public static class RegisterBackofficeUserHandler
{
    public static async Task Handle(
        RegisterBackofficeUser command, BackofficeUsersDbContext db, CancellationToken cancellationToken)
    {
        var displayName = command.DisplayName ?? command.Email ?? "Unknown";
        var email = command.Email ?? string.Empty;
        var user = await db.Users.FindAsync([command.UserId], cancellationToken);

        if (user is null)
        {
            db.Users.Add(new BackofficeUser(command.UserId, displayName, email));
            return;
        }

        user.DisplayName = displayName;
        user.Email = email;
    }
}
