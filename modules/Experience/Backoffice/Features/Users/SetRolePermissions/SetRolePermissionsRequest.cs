using System.ComponentModel.DataAnnotations;

namespace Backoffice.Features.Users;

internal sealed record SetRolePermissionsRequest([property: Required, MaxLength(50)] IReadOnlyList<string> Permissions);
