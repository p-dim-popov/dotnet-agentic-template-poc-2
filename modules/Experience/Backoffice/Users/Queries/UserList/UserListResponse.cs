namespace Backoffice.Users.Queries;

internal sealed record UserListResponse(Guid Id, string DisplayName, string Email, IReadOnlyList<Guid> RoleIds);
