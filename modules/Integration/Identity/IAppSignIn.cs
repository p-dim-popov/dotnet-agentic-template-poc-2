namespace Integration.Identity;

/// <summary>
/// What an app does with a proven identity, before its session starts. Each app registers one implementation,
/// keyed by the app's name. This module stores nothing, so the app turns the identity into our user id.
/// </summary>
public interface IAppSignIn
{
    /// <summary>Returns our user id for the person. The session cookie carries that id.</summary>
    Task<Guid> SignInAsync(ExternalIdentity identity, CancellationToken cancellationToken);
}

/// <summary>What the identity provider proved about the person who signs in.</summary>
/// <param name="EmailVerified">True when the provider says the person proved that the address is theirs.</param>
public sealed record ExternalIdentity(
    string Provider, string Subject, string? Email, bool EmailVerified, string? DisplayName);
