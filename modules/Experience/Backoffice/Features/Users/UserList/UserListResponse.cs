namespace Backoffice.Features.Users;

internal sealed record UserListResponse(Guid Id, string DisplayName, string Email, IReadOnlyList<Guid> RoleIds);
