using BackofficeUsers.Contracts;
using BackofficeUsers.Domain;
using BackofficeUsers.Persistence;
using Microsoft.EntityFrameworkCore;
using Platform.Kernel;

namespace BackofficeUsers.Features;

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
