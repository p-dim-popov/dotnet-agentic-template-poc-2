using System.ComponentModel.DataAnnotations;

namespace Backoffice.Users.Commands;

internal sealed record SetRolePermissionsRequest([property: Required, MaxLength(50)] IReadOnlyList<string> Permissions);
