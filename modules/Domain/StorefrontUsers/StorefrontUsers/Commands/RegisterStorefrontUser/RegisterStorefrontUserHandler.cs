using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using StorefrontUsers.Contracts;

namespace StorefrontUsers.Commands;

/// <summary>
/// Keeps the Storefront user record of everyone who signs in to the Storefront app.
/// A new user becomes a customer at once. The name is theirs to change afterwards.
/// The first admin, who is named in settings, also receives the admin role.
/// </summary>
public static class RegisterStorefrontUserHandler
{
    public const string CustomerRole = "Customer";

    public static async Task Handle(
        RegisterStorefrontUser command,
        StorefrontUsersDbContext db,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var user = await db.Users
            .Include(candidate => candidate.Roles)
            .SingleOrDefaultAsync(candidate => candidate.Id == command.UserId, cancellationToken);

        if (user is null)
        {
            user = new StorefrontUser(
                command.UserId, command.DisplayName ?? command.Email ?? "Customer", command.Email ?? string.Empty);

            var customer = await db.Roles.SingleOrDefaultAsync(role => role.Name == CustomerRole, cancellationToken);
            if (customer is not null)
            {
                user.SetRoles([customer.Id]);
            }

            db.Users.Add(user);
        }

        if (FirstAdmin.Is(configuration, command.Email, command.EmailVerified))
        {
            var admin = await db.Roles.SingleAsync(role => role.Name == StorefrontRole.Admin, cancellationToken);
            user.SetRoles([.. user.Roles.Select(assignment => assignment.RoleId), admin.Id]);
        }
    }
}
