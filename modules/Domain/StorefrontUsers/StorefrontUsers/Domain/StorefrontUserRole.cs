using Microsoft.EntityFrameworkCore;

namespace StorefrontUsers.Domain;

/// <summary>One role of one user.</summary>
[PrimaryKey(nameof(UserId), nameof(RoleId))]
public sealed class StorefrontUserRole
{
    private StorefrontUserRole()
    {
    }

    internal StorefrontUserRole(Guid userId, Guid roleId)
    {
        UserId = userId;
        RoleId = roleId;
    }

    public Guid UserId { get; private set; }

    public Guid RoleId { get; private set; }

    public StorefrontRole Role { get; private set; } = null!;
}
