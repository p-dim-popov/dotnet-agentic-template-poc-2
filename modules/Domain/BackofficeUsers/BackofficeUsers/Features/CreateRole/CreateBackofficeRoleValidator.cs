using BackofficeUsers.Contracts;
using FluentValidation;

namespace BackofficeUsers.Features;

public sealed class CreateBackofficeRoleValidator : AbstractValidator<CreateBackofficeRole>
{
    public CreateBackofficeRoleValidator() => RuleFor(command => command.Permissions).MustBeKnown();
}
