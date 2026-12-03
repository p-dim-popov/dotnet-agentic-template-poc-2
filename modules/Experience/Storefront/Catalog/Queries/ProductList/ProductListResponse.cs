namespace Storefront.Catalog.Queries;

internal sealed record ProductListResponse(Guid Id, string Name, decimal Price, string Currency, int InStock);
