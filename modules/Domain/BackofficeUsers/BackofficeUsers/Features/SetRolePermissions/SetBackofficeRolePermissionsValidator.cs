using BackofficeUsers.Contracts;
using FluentValidation;

namespace BackofficeUsers.Features;

public sealed class SetBackofficeRolePermissionsValidator : AbstractValidator<SetBackofficeRolePermissions>
{
    public SetBackofficeRolePermissionsValidator() => RuleFor(command => command.Permissions).MustBeKnown();
}
