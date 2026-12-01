namespace Storefront.Features.Session;

internal sealed record UserResponse(Guid UserId, string Name, string Email, IReadOnlyList<string> Permissions);
