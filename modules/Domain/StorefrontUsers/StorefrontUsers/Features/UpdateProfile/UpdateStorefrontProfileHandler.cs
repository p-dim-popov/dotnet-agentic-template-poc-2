using Platform.Kernel;
using StorefrontUsers.Contracts;
using StorefrontUsers.Domain;
using StorefrontUsers.Persistence;

namespace StorefrontUsers.Features;

public static class UpdateStorefrontProfileHandler
{
    public static async Task<Result> Handle(
        UpdateStorefrontProfile command, StorefrontUsersDbContext db, CancellationToken cancellationToken)
    {
        var user = await db.Users.FindAsync([command.UserId], cancellationToken);
        if (user is null)
        {
            return StorefrontUserErrors.UserNotFound;
        }

        user.DisplayName = command.DisplayName;
        return Result.Success();
    }
}
