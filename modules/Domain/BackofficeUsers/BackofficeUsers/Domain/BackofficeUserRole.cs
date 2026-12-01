using Microsoft.EntityFrameworkCore;

namespace BackofficeUsers.Domain;

/// <summary>One role of one user.</summary>
[PrimaryKey(nameof(UserId), nameof(RoleId))]
public sealed class BackofficeUserRole
{
    private BackofficeUserRole()
    {
    }

    internal BackofficeUserRole(Guid userId, Guid roleId)
    {
        UserId = userId;
        RoleId = roleId;
    }

    public Guid UserId { get; private set; }

    public Guid RoleId { get; private set; }

    public BackofficeRole Role { get; private set; } = null!;
}
