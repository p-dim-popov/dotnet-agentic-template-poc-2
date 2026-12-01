using System.ComponentModel.DataAnnotations;
using Platform.Kernel;

namespace StorefrontUsers.Domain;

/// <summary>A person's user record in the Storefront app. The id is our user id from Integration.Identity.</summary>
public sealed class StorefrontUser : Entity
{
    private readonly List<StorefrontUserRole> _roles = [];

    private StorefrontUser()
    {
    }

    internal StorefrontUser(Guid userId, string displayName, string email)
    {
        Id = userId;
        DisplayName = displayName;
        Email = email;
    }

    [MaxLength(200)]
    public string DisplayName { get; internal set; } = null!;

    [MaxLength(320)]
    public string Email { get; internal set; } = null!;

    public IReadOnlyList<StorefrontUserRole> Roles => _roles;

    internal void SetRoles(IEnumerable<Guid> roleIds)
    {
        var wanted = roleIds.ToHashSet();
        _roles.RemoveAll(assignment => !wanted.Contains(assignment.RoleId));
        _roles.AddRange(wanted
            .Where(roleId => _roles.All(assignment => assignment.RoleId != roleId))
            .Select(roleId => new StorefrontUserRole(Id, roleId)));
    }
}
