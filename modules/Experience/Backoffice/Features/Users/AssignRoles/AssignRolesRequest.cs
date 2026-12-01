using System.ComponentModel.DataAnnotations;

namespace Backoffice.Features.Users;

internal sealed record AssignRolesRequest([property: Required, MaxLength(20)] IReadOnlyList<Guid> RoleIds);
