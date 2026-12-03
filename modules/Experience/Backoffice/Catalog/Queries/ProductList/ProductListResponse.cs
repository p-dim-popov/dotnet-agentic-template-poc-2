namespace Backoffice.Catalog.Queries;

internal sealed record ProductListResponse(
    Guid Id, string Sku, string Name, decimal Price, string Currency, bool IsAvailable, int OnHand, int Reserved);
