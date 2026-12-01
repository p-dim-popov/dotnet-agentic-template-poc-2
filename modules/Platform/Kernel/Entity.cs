using System.ComponentModel.DataAnnotations.Schema;

namespace Platform.Kernel;

/// <summary>An object with an identity. Only its owning module changes it.</summary>
public abstract class Entity
{
    // The id is made here, not by the database. EF Core then treats an entity it has not seen as new.
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public Guid Id { get; protected init; } = Guid.CreateVersion7();
}

/// <summary>The root of a consistency boundary. It raises domain events that stay inside its module.</summary>
public abstract class AggregateRoot : Entity
{
    private readonly List<object> _domainEvents = [];

    [NotMapped]
    public IReadOnlyList<object> DomainEvents => _domainEvents;

    protected void Raise(object domainEvent) => _domainEvents.Add(domainEvent);
}
