using Microsoft.EntityFrameworkCore;
using StorefrontUsers.Contracts;

namespace StorefrontUsers.Commands;

/// <summary>
/// Keeps the Storefront user record of everyone who signs in to the Storefront app.
/// A new user becomes a customer at once. The name is theirs to change afterwards.
/// </summary>
public static class RegisterStorefrontUserHandler
{
    public const string CustomerRole = "Customer";

    public static async Task Handle(
        RegisterStorefrontUser command, StorefrontUsersDbContext db, CancellationToken cancellationToken)
    {
        if (await db.Users.AnyAsync(user => user.Id == command.UserId, cancellationToken))
        {
            return;
        }

        var user = new StorefrontUser(
            command.UserId, command.DisplayName ?? command.Email ?? "Customer", command.Email ?? string.Empty);

        var customer = await db.Roles.SingleOrDefaultAsync(role => role.Name == CustomerRole, cancellationToken);
        if (customer is not null)
        {
            user.SetRoles([customer.Id]);
        }

        db.Users.Add(user);
    }
}
