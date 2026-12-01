using BackofficeUsers.Domain;
using Microsoft.EntityFrameworkCore;
using Platform.Persistence;

namespace Backoffice.Features.Users;

internal static class UserListQuery
{
    public static async Task<IReadOnlyList<UserListResponse>> RunAsync(
        ReadDbContext db, CancellationToken cancellationToken) => await db.Set<BackofficeUser>()
        .OrderBy(user => user.DisplayName)
        .Select(user => new UserListResponse(
            user.Id,
            user.DisplayName,
            user.Email,
            user.Roles.Select(assignment => assignment.RoleId).ToList()))
        .ToListAsync(cancellationToken);
}
