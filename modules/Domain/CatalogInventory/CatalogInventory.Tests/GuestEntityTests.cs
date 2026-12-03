using Catalog.Domain;
using Catalog.Persistence;
using CatalogInventory.Domain;
using CatalogInventory.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace CatalogInventory.Tests;

/// <summary>
/// The guest-entity convention: StockItem links to Product, which Catalog owns.
/// Each module has its own context, schema, migrations and history table.
/// </summary>
public sealed class GuestEntityTests(TestHost host)
{
    [Fact]
    public async Task Each_module_has_its_own_schema_and_history_table()
    {
        var tables = await host.InScope(async services =>
        {
            var db = services.GetRequiredService<CatalogInventoryDbContext>();
            return await db.Database
                .SqlQuery<string>($"select table_schema || '.' || table_name as \"Value\" from information_schema.tables")
                .ToListAsync(TestContext.Current.CancellationToken);
        });

        Assert.Contains("catalog.products", tables);
        Assert.Contains("catalog.__ef_migrations_history", tables);
        Assert.Contains("catalog_inventory.stock_items", tables);
        Assert.Contains("catalog_inventory.__ef_migrations_history", tables);
        Assert.DoesNotContain("catalog_inventory.products", tables);
    }

    [Fact]
    public async Task The_guest_maps_to_the_owners_table_with_the_owners_rules()
    {
        await host.InScope(services =>
        {
            var owner = services.GetRequiredService<CatalogDbContext>()
                .GetService<IDesignTimeModel>().Model.FindEntityType(typeof(Product))!;
            var guest = services.GetRequiredService<CatalogInventoryDbContext>()
                .GetService<IDesignTimeModel>().Model.FindEntityType(typeof(Product))!;

            Assert.Equal("catalog", guest.GetSchema());
            Assert.Equal(owner.GetTableName(), guest.GetTableName());
            Assert.False(owner.IsTableExcludedFromMigrations());
            Assert.True(guest.IsTableExcludedFromMigrations());
            Assert.Equal(Columns(owner), Columns(guest));
            return Task.CompletedTask;
        });

        static string[] Columns(IEntityType entityType) =>
        [
            .. entityType.GetProperties()
                .Select(property => $"{property.GetColumnName()} {property.GetColumnType()}")
                .Concat(entityType.GetComplexProperties().SelectMany(complex => Flatten(complex.ComplexType)))
                .Order(),
        ];

        static IEnumerable<string> Flatten(IComplexType complexType) => complexType.GetProperties()
            .Select(property => $"{property.GetColumnName()} {property.GetColumnType()}")
            .Concat(complexType.GetComplexProperties().SelectMany(nested => Flatten(nested.ComplexType)));
    }

    [Fact]
    public async Task The_database_enforces_the_link_across_schemas()
    {
        var failure = await Assert.ThrowsAsync<DbUpdateException>(() => host.InScope(async services =>
        {
            var db = services.GetRequiredService<CatalogInventoryDbContext>();
            db.StockItems.Add(new StockItem(productId: Guid.CreateVersion7()));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }));

        var postgres = Assert.IsType<PostgresException>(failure.InnerException);
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, postgres.SqlState);
        Assert.Equal("fk_stock_items_products_product_id", postgres.ConstraintName);
    }

    [Fact]
    public async Task A_query_joins_the_guest_through_a_normal_navigation()
    {
        var productId = await AddProduct("SKU-GUEST-1", "Guest proof", 12.50m);

        await host.InScope(async services =>
        {
            var inventory = services.GetRequiredService<CatalogInventoryDbContext>();
            inventory.StockItems.Add(new StockItem(productId));
            await inventory.SaveChangesAsync(TestContext.Current.CancellationToken);
        });

        var row = await host.InScope(services => services.GetRequiredService<CatalogInventoryDbContext>().StockItems
            .AsNoTracking()
            .Where(item => item.Product.Sku == "SKU-GUEST-1")
            .Select(item => new { item.Product.Name, item.Product.Price.Amount, item.Product.Price.Currency.Code })
            .SingleAsync(TestContext.Current.CancellationToken));

        Assert.Equal("Guest proof", row.Name);
        Assert.Equal(12.50m, row.Amount);
        Assert.Equal("EUR", row.Code);
    }

    [Fact]
    public async Task Saving_through_the_guest_host_writes_only_its_own_rows()
    {
        var productId = await AddProduct("SKU-GUEST-2", "Untouched", 1m);

        var written = await host.InScope(async services =>
        {
            var inventory = services.GetRequiredService<CatalogInventoryDbContext>();
            var product = await inventory.Set<Product>().SingleAsync(
                candidate => candidate.Id == productId, TestContext.Current.CancellationToken);
            inventory.StockItems.Add(new StockItem(product.Id));
            return await inventory.SaveChangesAsync(TestContext.Current.CancellationToken);
        });

        Assert.Equal(1, written);
    }

    // Product's constructor and setters are internal to Catalog, so `new Product(...)` does not
    // compile in this module. The test adds the row the way another process would: with SQL.
    private Task<Guid> AddProduct(string sku, string name, decimal price) => host.InScope(async services =>
    {
        var id = Guid.CreateVersion7();
        await services.GetRequiredService<CatalogDbContext>().Database.ExecuteSqlAsync(
            $"""
             insert into catalog.products (id, sku, name, is_available, price_amount, price_currency_code)
             values ({id}, {sku}, {name}, true, {price}, 'EUR')
             """,
            TestContext.Current.CancellationToken);
        return id;
    });

    [Fact]
    public async Task No_module_has_pending_model_changes()
    {
        await host.InScope(services =>
        {
            Assert.False(services.GetRequiredService<CatalogDbContext>().Database.HasPendingModelChanges());
            Assert.False(services.GetRequiredService<CatalogInventoryDbContext>().Database.HasPendingModelChanges());
            return Task.CompletedTask;
        });
    }
}
