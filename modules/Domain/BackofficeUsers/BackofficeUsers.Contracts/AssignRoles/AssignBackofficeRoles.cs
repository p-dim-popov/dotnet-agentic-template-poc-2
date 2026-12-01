namespace BackofficeUsers.Contracts;

/// <summary>Replaces the roles of a user.</summary>
public sealed record AssignBackofficeRoles(Guid UserId, IReadOnlyList<Guid> RoleIds);
