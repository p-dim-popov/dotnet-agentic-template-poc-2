using System.ComponentModel.DataAnnotations;
using Platform.Kernel;

namespace BackofficeUsers.Domain;

/// <summary>A person's user record in the Backoffice app. The id is our user id from Integration.Identity.</summary>
public sealed class BackofficeUser : Entity
{
    private readonly List<BackofficeUserRole> _roles = [];

    private BackofficeUser()
    {
    }

    internal BackofficeUser(Guid userId, string displayName, string email)
    {
        Id = userId;
        DisplayName = displayName;
        Email = email;
    }

    [MaxLength(200)]
    public string DisplayName { get; internal set; } = null!;

    [MaxLength(320)]
    public string Email { get; internal set; } = null!;

    public IReadOnlyList<BackofficeUserRole> Roles => _roles;

    internal void SetRoles(IEnumerable<Guid> roleIds)
    {
        var wanted = roleIds.ToHashSet();
        _roles.RemoveAll(assignment => !wanted.Contains(assignment.RoleId));
        _roles.AddRange(wanted
            .Where(roleId => _roles.All(assignment => assignment.RoleId != roleId))
            .Select(roleId => new BackofficeUserRole(Id, roleId)));
    }
}
