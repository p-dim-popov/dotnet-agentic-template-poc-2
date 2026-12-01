using FluentValidation;
using ModuleName.Contracts;

namespace ModuleName.Features;

/// <summary>Business rules only. Delete this file when the command has none.</summary>
public sealed class FeatureNameValidator : AbstractValidator<FeatureName>
{
    public FeatureNameValidator() => RuleFor(command => command.Id).NotEmpty();
}
