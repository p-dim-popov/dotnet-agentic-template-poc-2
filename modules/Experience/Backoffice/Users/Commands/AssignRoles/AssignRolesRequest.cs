using System.ComponentModel.DataAnnotations;

namespace Backoffice.Users.Commands;

internal sealed record AssignRolesRequest([property: Required, MaxLength(20)] IReadOnlyList<Guid> RoleIds);
