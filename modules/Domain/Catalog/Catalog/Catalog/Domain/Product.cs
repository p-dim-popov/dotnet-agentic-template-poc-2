using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Platform.Kernel;
using Platform.Money;

namespace Catalog.Domain;

[Index(nameof(Sku), IsUnique = true)]
public sealed class Product : Entity
{
    private Product()
    {
    }

    internal Product(string sku, string name, Money price)
    {
        Sku = sku;
        Name = name;
        Price = price;
    }

    [MaxLength(40)]
    public string Sku { get; internal set; } = null!;

    [MaxLength(200)]
    public string Name { get; internal set; } = null!;

    public Money Price { get; internal set; } = null!;

    public bool IsAvailable { get; internal set; } = true;
}
