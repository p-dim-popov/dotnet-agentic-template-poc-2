using System.ComponentModel.DataAnnotations.Schema;

namespace Platform.Money;

/// <summary>An amount in one currency. The mapping lives here, once, for every module that stores money.</summary>
[ComplexType]
public sealed record Money
{
    public Money(decimal amount, Currency currency)
    {
        Amount = amount;
        Currency = currency;
    }

    // For EF Core, which fills the properties after construction.
    private Money() => Currency = null!;

    [Column(TypeName = "numeric(18,2)")]
    public decimal Amount { get; private init; }

    public Currency Currency { get; private init; }

    public static Money Zero(Currency currency) => new(0m, currency);

    public Money Add(Money other) => new(Amount + Same(other).Amount, Currency);

    public Money Multiply(int quantity) => new(Amount * quantity, Currency);

    private Money Same(Money other) => other.Currency == Currency
        ? other
        : throw new InvalidOperationException($"Cannot combine {Currency.Code} with {other.Currency.Code}.");
}
