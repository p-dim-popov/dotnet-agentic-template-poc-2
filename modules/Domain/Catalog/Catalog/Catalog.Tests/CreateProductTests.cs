using Catalog.Contracts;
using Catalog.Persistence;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Platform.Kernel;
using Platform.Money;
using Wolverine.Tracking;

namespace Catalog.Tests;

public sealed class CreateProductTests(TestHost host)
{
    [Fact]
    public async Task Saves_the_product_and_publishes_the_event_in_one_step()
    {
        var command = new CreateProduct("SKU-CREATE-1", "Oolong tea", new Money(9.90m, Currency.Eur));

        var (session, result) = await host.Host.InvokeMessageAndWaitAsync<Result<Guid>>(command);

        Assert.True(result!.IsSuccess);
        // No module in this test host handles the event, so Wolverine records it under NoRoutes.
        var published = session.NoRoutes.SingleMessage<ProductCreated>();
        Assert.Equal(result.Value, published.ProductId);

        var saved = await host.InScope(services => services.GetRequiredService<CatalogDbContext>().Products
            .SingleAsync(product => product.Id == result.Value, TestContext.Current.CancellationToken));
        Assert.Equal("Oolong tea", saved.Name);
        Assert.Equal(new Money(9.90m, Currency.Eur), saved.Price);
    }

    [Fact]
    public async Task Refuses_a_sku_that_is_taken()
    {
        var command = new CreateProduct("SKU-CREATE-2", "First", new Money(1m, Currency.Eur));
        await host.Host.InvokeMessageAndWaitAsync<Result<Guid>>(command);

        var (session, result) = await host.Host.InvokeMessageAndWaitAsync<Result<Guid>>(command with { Name = "Second" });

        Assert.False(result!.IsSuccess);
        Assert.Equal("catalog.sku_taken", result.Error.Code);
        Assert.Empty(session.NoRoutes.MessagesOf<ProductCreated>());
    }

    [Fact]
    public async Task The_validator_runs_before_the_handler()
    {
        var command = new CreateProduct("SKU-CREATE-3", "Wrong currency", new Money(1m, new Currency("JPY")));

        var failure = await Assert.ThrowsAsync<ValidationException>(
            () => host.Host.InvokeMessageAndWaitAsync<Result<Guid>>(command));

        Assert.Equal("currency", Assert.Single(failure.Errors).PropertyName);
        var exists = await host.InScope(services => services.GetRequiredService<CatalogDbContext>().Products
            .AnyAsync(product => product.Sku == "SKU-CREATE-3", TestContext.Current.CancellationToken));
        Assert.False(exists);
    }
}
