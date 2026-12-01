namespace Storefront.Features.Catalog;

internal sealed record ProductListResponse(Guid Id, string Name, decimal Price, string Currency, int InStock);
