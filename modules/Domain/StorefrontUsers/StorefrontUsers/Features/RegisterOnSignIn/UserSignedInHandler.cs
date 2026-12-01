using Integration.Identity.Contracts;
using Microsoft.EntityFrameworkCore;
using StorefrontUsers.Domain;
using StorefrontUsers.Persistence;

namespace StorefrontUsers.Features;

/// <summary>
/// Keeps the Storefront user record of everyone who signs in to the Storefront app.
/// A new user becomes a customer at once. The name is theirs to change afterwards.
/// </summary>
public static class UserSignedInHandler
{
    public const string App = "Storefront";
    public const string CustomerRole = "Customer";

    public static async Task Handle(UserSignedIn @event, StorefrontUsersDbContext db, CancellationToken cancellationToken)
    {
        if (@event.App != App || await db.Users.AnyAsync(user => user.Id == @event.UserId, cancellationToken))
        {
            return;
        }

        var user = new StorefrontUser(
            @event.UserId, @event.DisplayName ?? @event.Email ?? "Customer", @event.Email ?? string.Empty);

        var customer = await db.Roles.SingleOrDefaultAsync(role => role.Name == CustomerRole, cancellationToken);
        if (customer is not null)
        {
            user.SetRoles([customer.Id]);
        }

        db.Users.Add(user);
    }
}
