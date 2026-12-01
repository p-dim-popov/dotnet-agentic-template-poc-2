using BackofficeUsers.Domain;
using BackofficeUsers.Persistence;
using Integration.Identity.Contracts;

namespace BackofficeUsers.Features;

/// <summary>
/// Keeps the Backoffice user record of everyone who signs in to the Backoffice app.
/// A new user has no role, so they can do nothing until an admin gives them one.
/// </summary>
public static class UserSignedInHandler
{
    public const string App = "Backoffice";

    public static async Task Handle(UserSignedIn @event, BackofficeUsersDbContext db, CancellationToken cancellationToken)
    {
        if (@event.App != App)
        {
            return;
        }

        var displayName = @event.DisplayName ?? @event.Email ?? "Unknown";
        var email = @event.Email ?? string.Empty;
        var user = await db.Users.FindAsync([@event.UserId], cancellationToken);

        if (user is null)
        {
            db.Users.Add(new BackofficeUser(@event.UserId, displayName, email));
            return;
        }

        user.DisplayName = displayName;
        user.Email = email;
    }
}
