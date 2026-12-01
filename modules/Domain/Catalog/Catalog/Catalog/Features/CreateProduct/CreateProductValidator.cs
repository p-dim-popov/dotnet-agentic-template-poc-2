using Catalog.Contracts;
using FluentValidation;

namespace Catalog.Features;

/// <summary>Business rules only. Length and range checks sit on the request in the app.</summary>
public sealed class CreateProductValidator : AbstractValidator<CreateProduct>
{
    private static readonly string[] SoldIn = ["EUR", "USD"];

    public CreateProductValidator()
    {
        RuleFor(command => command.Price.Currency.Code)
            .Must(code => SoldIn.Contains(code))
            .OverridePropertyName("currency")
            .WithMessage("The shop sells in EUR and USD only.");
    }
}
