using FluentValidation;
using Orders.Contracts;

namespace Orders.Application.Features;

/// <summary>
/// A business rule that needs no order: a customer places an order for themselves, so the id is never empty.
/// The rules about lines live in the aggregate, where every use case meets them.
/// </summary>
public sealed class PlaceOrderValidator : AbstractValidator<PlaceOrder>
{
    public PlaceOrderValidator()
    {
        RuleFor(command => command.CustomerId).NotEmpty().WithMessage("An order belongs to a customer.");
    }
}
