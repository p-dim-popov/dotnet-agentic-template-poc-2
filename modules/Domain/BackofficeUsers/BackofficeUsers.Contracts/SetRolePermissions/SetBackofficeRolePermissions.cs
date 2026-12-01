namespace BackofficeUsers.Contracts;

/// <summary>Replaces the permissions of a role. The change applies on the next request of every user who holds it.</summary>
public sealed record SetBackofficeRolePermissions(Guid RoleId, IReadOnlyList<string> Permissions);
