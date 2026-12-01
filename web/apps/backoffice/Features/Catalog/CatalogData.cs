using System.Reactive;
using Backoffice.Web.Client;
using Backoffice.Web.Client.Models;
using Fetchling.Core;

namespace Backoffice.Web.Features.Catalog;

/// <summary>
/// The queries and mutations of the catalog screens. Every API call of this feature is in this file.
/// </summary>
internal sealed class CatalogData : IDisposable
{
    private static readonly QueryKey ProductsKey = QueryKey.From("products");

    private readonly BackofficeApi _api;
    private readonly IQueryClient _queries;

    public CatalogData(BackofficeApi api, IQueryClient queries)
    {
        _api = api;
        _queries = queries;

        Products = queries.CreateQuery(new QueryOptions<Unit, List<ProductListResponse>>
        {
            Name = "products",
            KeyFactory = _ => ProductsKey,
            Fetcher = async (_, cancellationToken) =>
                await api.Api.V1.Products.GetAsync(cancellationToken: cancellationToken) ?? [],
        });
    }

    /// <summary>Operation ProductList. Shared by every screen that shows it.</summary>
    public IQuery<Unit, List<ProductListResponse>> Products { get; }

    // Each method below makes a new mutation. The component that asks for it owns it and disposes it,
    // so one form never shows the progress or the error of another.

    /// <summary>Operation CreateProduct.</summary>
    public IMutation<CreateProductRequest, CreateProductResponse> CreateProduct() =>
        _queries.CreateMutation(new MutationOptions<CreateProductRequest, CreateProductResponse>
        {
            Name = "createProduct",
            Mutator = async (body, cancellationToken) =>
                await _api.Api.V1.Products.PostAsync(body, cancellationToken: cancellationToken)
                ?? throw new InvalidOperationException("The backend sent no product id."),
            InvalidateKeys = [ProductsKey],
        });

    /// <summary>Operation ChangeProductPrice.</summary>
    public IMutation<PriceChange, Unit> ChangePrice() =>
        _queries.CreateMutation(new MutationOptions<PriceChange, Unit>
        {
            Name = "changeProductPrice",
            Mutator = async (change, cancellationToken) =>
            {
                await _api.Api.V1.Products[change.ProductId].Price.PutAsync(change.Body, cancellationToken: cancellationToken);
                return Unit.Default;
            },
            InvalidateKeys = [ProductsKey],
        });

    /// <summary>Operation ReceiveStock.</summary>
    public IMutation<StockReceipt, Unit> ReceiveStock() =>
        _queries.CreateMutation(new MutationOptions<StockReceipt, Unit>
        {
            Name = "receiveStock",
            Mutator = async (receipt, cancellationToken) =>
            {
                await _api.Api.V1.Products[receipt.ProductId].StockReceipts.PostAsync(receipt.Body, cancellationToken: cancellationToken);
                return Unit.Default;
            },
            InvalidateKeys = [ProductsKey],
        });

    public void Dispose() => Products.Dispose();
}

internal sealed record PriceChange(Guid ProductId, ChangeProductPriceRequest Body);

internal sealed record StockReceipt(Guid ProductId, ReceiveStockRequest Body);
