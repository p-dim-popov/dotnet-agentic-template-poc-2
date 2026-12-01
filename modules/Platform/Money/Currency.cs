using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Platform.Money;

/// <summary>An ISO 4217 currency code.</summary>
[ComplexType]
public sealed record Currency
{
    public static readonly Currency Eur = new("EUR");
    public static readonly Currency Usd = new("USD");

    // For EF Core, which fills the properties after construction.
    private Currency() => Code = null!;

    public Currency(string code)
    {
        if (code is not { Length: 3 } || !code.All(char.IsAsciiLetterUpper))
        {
            throw new ArgumentException("A currency code has three capital letters.", nameof(code));
        }

        Code = code;
    }

    [MaxLength(3)]
    public string Code { get; private init; }
}
