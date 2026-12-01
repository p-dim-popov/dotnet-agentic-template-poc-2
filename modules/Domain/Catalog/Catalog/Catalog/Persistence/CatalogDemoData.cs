using Catalog.Domain;
using Microsoft.EntityFrameworkCore;
using Platform.Money;
using Platform.Persistence;

namespace Catalog.Persistence;

internal sealed class CatalogDemoData(CatalogDbContext db) : IDemoData
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await db.Products.AnyAsync(cancellationToken))
        {
            return;
        }

        db.Products.AddRange(
            new Product("TEA-GREEN-100", "Green tea, 100 g", new Money(6.50m, Currency.Eur)),
            new Product("TEA-BLACK-100", "Black tea, 100 g", new Money(5.90m, Currency.Eur)),
            new Product("POT-CAST-1L", "Cast iron teapot, 1 l", new Money(48.00m, Currency.Eur)));

        await db.SaveChangesAsync(cancellationToken);
    }
}
