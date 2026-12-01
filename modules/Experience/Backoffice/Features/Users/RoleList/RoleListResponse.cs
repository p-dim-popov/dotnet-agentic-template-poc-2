namespace Backoffice.Features.Users;

internal sealed record RoleListResponse(IReadOnlyList<RoleListItem> Roles, IReadOnlyList<string> AvailablePermissions);

internal sealed record RoleListItem(Guid Id, string Name, IReadOnlyList<string> Permissions);
