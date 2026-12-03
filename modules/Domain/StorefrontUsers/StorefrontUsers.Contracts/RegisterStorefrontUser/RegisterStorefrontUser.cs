namespace StorefrontUsers.Contracts;

/// <summary>
/// Someone signs in to the Storefront app. The app sends this during sign-in, before the session starts,
/// so the user record exists when the first request arrives. The user id is our own, from Accounts.
/// </summary>
/// <param name="EmailVerified">True when the identity provider says the address is proven. The first-admin rule needs it.</param>
public sealed record RegisterStorefrontUser(Guid UserId, string? Email, bool EmailVerified, string? DisplayName);
