using BackofficeUsers.Contracts;
using Platform.Kernel;

namespace BackofficeUsers.Commands;

public static class SetBackofficeRolePermissionsHandler
{
    public static async Task<Result> Handle(
        SetBackofficeRolePermissions command, BackofficeUsersDbContext db, CancellationToken cancellationToken)
    {
        var role = await db.Roles.FindAsync([command.RoleId], cancellationToken);
        if (role is null)
        {
            return BackofficeUserErrors.RoleNotFound;
        }

        role.Permissions = [.. command.Permissions.Distinct().Order(StringComparer.Ordinal)];
        return Result.Success();
    }
}
