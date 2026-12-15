namespace Core.Shared;

// Base de toda entidad: Id Guid v7 (ordenable en el tiempo) y eventos de dominio pendientes de publicar.
public abstract class Entity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public Guid Id { get; protected init; } = Guid.CreateVersion7();

    // Wolverine los extrae al guardar (PublishDomainEventsFromEntityFrameworkCore) y los publica vía outbox.
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public void ClearDomainEvents() => _domainEvents.Clear();

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
}
