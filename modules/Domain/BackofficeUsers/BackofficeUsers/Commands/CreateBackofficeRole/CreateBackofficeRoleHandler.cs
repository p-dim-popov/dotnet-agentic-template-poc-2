using BackofficeUsers.Contracts;
using Microsoft.EntityFrameworkCore;
using Platform.Kernel;

namespace BackofficeUsers.Commands;

public static class CreateBackofficeRoleHandler
{
    public static async Task<Result<Guid>> Handle(
        CreateBackofficeRole command, BackofficeUsersDbContext db, CancellationToken cancellationToken)
    {
        if (await db.Roles.AnyAsync(role => role.Name == command.Name, cancellationToken))
        {
            return BackofficeUserErrors.RoleNameTaken;
        }

        var role = new BackofficeRole(command.Name, command.Permissions);
        db.Roles.Add(role);

        return role.Id;
    }
}
