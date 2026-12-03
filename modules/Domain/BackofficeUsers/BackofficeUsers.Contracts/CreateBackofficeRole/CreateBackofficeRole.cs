namespace BackofficeUsers.Contracts;

/// <summary>Creates a role. Returns the role id.</summary>
public sealed record CreateBackofficeRole(string Name, IReadOnlyList<string> Permissions);
