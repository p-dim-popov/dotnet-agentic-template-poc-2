using BackofficeUsers.Permissions;
using FluentValidation;

namespace BackofficeUsers.Features;

/// <summary>The one rule that the role commands share: a role holds only permissions that exist in code.</summary>
internal static class KnownPermissions
{
    public static void MustBeKnown<T>(this IRuleBuilder<T, IReadOnlyList<string>> permissions) => permissions
        .Must(list => list.All(BackofficePermissions.All.Contains))
        .WithMessage("A role holds only permissions that the app defines.");
}
