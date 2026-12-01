using Catalog.Contracts;
using Catalog.Domain;
using Catalog.Persistence;
using Microsoft.EntityFrameworkCore;
using Platform.Kernel;
using Wolverine;

namespace Catalog.Features;

public static class CreateProductHandler
{
    public static async Task<Result<Guid>> Handle(
        CreateProduct command, CatalogDbContext db, IMessageBus bus, CancellationToken cancellationToken)
    {
        if (await db.Products.AnyAsync(product => product.Sku == command.Sku, cancellationToken))
        {
            return CatalogErrors.SkuTaken;
        }

        var product = new Product(command.Sku, command.Name, command.Price);
        db.Products.Add(product);

        // Wolverine saves the product and stores the event in one transaction.
        await bus.PublishAsync(new ProductCreated(product.Id, product.Sku));

        return product.Id;
    }
}
