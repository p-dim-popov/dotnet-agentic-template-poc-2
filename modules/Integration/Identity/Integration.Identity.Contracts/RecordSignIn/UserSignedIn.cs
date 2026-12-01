using Platform.Messaging;

namespace Integration.Identity.Contracts;

/// <summary>Someone signed in to an app. The app's users module reacts and keeps its own user record.</summary>
public sealed record UserSignedIn(Guid UserId, string App, string? Email, string? DisplayName) : IIntegrationEvent;
