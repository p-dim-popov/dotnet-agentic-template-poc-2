using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Validation;

namespace Backoffice.Web.Features.Users;

// These rules mirror the backend's rules, which are in openapi.json, so the user sees a mistake early.
// The backend holds the rule itself and checks every request again.

[ValidatableType]
internal sealed class AssignRolesModel
{
    [MaxLength(20, ErrorMessage = "A user has at most 20 roles.")]
    public List<Guid> RoleIds { get; set; } = [];
}

[ValidatableType]
internal sealed class RolePermissionsModel
{
    [MaxLength(50, ErrorMessage = "A role has at most 50 permissions.")]
    public List<string> Permissions { get; set; } = [];
}

[ValidatableType]
internal sealed class NewRoleModel
{
    [Required(ErrorMessage = "Enter a name.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "A name has 2 to 100 characters.")]
    public string? Name { get; set; }

    [MaxLength(50, ErrorMessage = "A role has at most 50 permissions.")]
    public List<string> Permissions { get; set; } = [];
}
