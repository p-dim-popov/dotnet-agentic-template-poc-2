using BackofficeUsers.Contracts;
using BackofficeUsers.Domain;
using BackofficeUsers.Persistence;
using Microsoft.EntityFrameworkCore;
using Platform.Kernel;

namespace BackofficeUsers.Features;

public static class AssignBackofficeRolesHandler
{
    public static async Task<Result> Handle(
        AssignBackofficeRoles command, BackofficeUsersDbContext db, CancellationToken cancellationToken)
    {
        var user = await db.Users
            .Include(candidate => candidate.Roles)
            .SingleOrDefaultAsync(candidate => candidate.Id == command.UserId, cancellationToken);
        if (user is null)
        {
            return BackofficeUserErrors.UserNotFound;
        }

        var known = await db.Roles.CountAsync(role => command.RoleIds.Contains(role.Id), cancellationToken);
        if (known != command.RoleIds.Distinct().Count())
        {
            return BackofficeUserErrors.RoleNotFound;
        }

        user.SetRoles(command.RoleIds);
        return Result.Success();
    }
}
