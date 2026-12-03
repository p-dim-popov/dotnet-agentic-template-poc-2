namespace BackofficeUsers.Contracts;

/// <summary>
/// Someone signs in to the Backoffice app. The app sends this during sign-in, before the session starts,
/// so the user record exists when the first request arrives. The user id is our own, from Accounts.
/// </summary>
public sealed record RegisterBackofficeUser(Guid UserId, string? Email, string? DisplayName);
