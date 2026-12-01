using Wolverine;

namespace Platform.Messaging;

/// <summary>
/// A fact that a module publishes for other modules. It is a record in the module's Contracts project.
/// Events are delivered at least once and retried. Commands are not marked and fail at once.
/// </summary>
public interface IIntegrationEvent : IMessage;
