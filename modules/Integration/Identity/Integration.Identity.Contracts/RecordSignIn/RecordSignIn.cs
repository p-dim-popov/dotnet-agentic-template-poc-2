namespace Integration.Identity.Contracts;

/// <summary>
/// Records that the identity provider proved who someone is. Returns our own user id for them,
/// and creates the root account on the first sign-in.
/// </summary>
public sealed record RecordSignIn(string Provider, string Subject, string App, string? Email, string? DisplayName);
