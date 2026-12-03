using System.ComponentModel.DataAnnotations;

namespace Backoffice.Users.Commands;

internal sealed record CreateRoleRequest(
    [property: Required, StringLength(100, MinimumLength = 2)] string Name,
    [property: Required, MaxLength(50)] IReadOnlyList<string> Permissions);
