using Catalog.Contracts;
using Catalog.Domain;
using Catalog.Persistence;
using Platform.Kernel;
using Wolverine;

namespace Catalog.Features;

public static class ChangeProductPriceHandler
{
    public static async Task<Result> Handle(
        ChangeProductPrice command, CatalogDbContext db, IMessageBus bus, CancellationToken cancellationToken)
    {
        var product = await db.Products.FindAsync([command.ProductId], cancellationToken);
        if (product is null)
        {
            return CatalogErrors.ProductNotFound;
        }

        if (product.Price.Currency != command.Price.Currency)
        {
            return CatalogErrors.CurrencyChange;
        }

        if (product.Price == command.Price)
        {
            return Result.Success();
        }

        product.Price = command.Price;
        await bus.PublishAsync(new ProductPriceChanged(product.Id, product.Price));

        return Result.Success();
    }
}
