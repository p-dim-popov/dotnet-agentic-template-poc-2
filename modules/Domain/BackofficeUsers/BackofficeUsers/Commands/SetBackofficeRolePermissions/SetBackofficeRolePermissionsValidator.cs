using BackofficeUsers.Contracts;
using FluentValidation;

namespace BackofficeUsers.Commands;

public sealed class SetBackofficeRolePermissionsValidator : AbstractValidator<SetBackofficeRolePermissions>
{
    public SetBackofficeRolePermissionsValidator() => RuleFor(command => command.Permissions).MustBeKnown();
}
