namespace StorefrontUsers.Contracts;

/// <summary>Changes the name that the shop shows for a customer.</summary>
public sealed record UpdateStorefrontProfile(Guid UserId, string DisplayName);
