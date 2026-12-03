using BackofficeUsers.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace BackofficeUsers.Commands;

/// <summary>
/// Keeps the Backoffice user record of everyone who signs in to the Backoffice app.
/// A new user has no role, so they can do nothing until an admin gives them one.
/// The exception is the first admin, who is named in settings.
/// </summary>
public static class RegisterBackofficeUserHandler
{
    public static async Task Handle(
        RegisterBackofficeUser command,
        BackofficeUsersDbContext db,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var displayName = command.DisplayName ?? command.Email ?? "Unknown";
        var email = command.Email ?? string.Empty;
        var user = await db.Users
            .Include(candidate => candidate.Roles)
            .SingleOrDefaultAsync(candidate => candidate.Id == command.UserId, cancellationToken);

        if (user is null)
        {
            user = new BackofficeUser(command.UserId, displayName, email);
            db.Users.Add(user);
        }
        else
        {
            user.DisplayName = displayName;
            user.Email = email;
        }

        if (FirstAdmin.Is(configuration, command.Email, command.EmailVerified))
        {
            var admin = await db.Roles.SingleAsync(role => role.Name == BackofficeRole.Admin, cancellationToken);
            user.SetRoles([.. user.Roles.Select(assignment => assignment.RoleId), admin.Id]);
        }
    }
}
