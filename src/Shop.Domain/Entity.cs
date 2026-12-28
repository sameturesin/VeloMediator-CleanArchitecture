using VeloMediator;

namespace Shop.Domain;

/// <summary>Collects what has happened. The events are handled when the entity is saved.</summary>
public abstract class Entity : IHasDomainEvents
{
    private readonly List<INotification> _events = [];

    public IReadOnlyCollection<INotification> DomainEvents => _events;

    public void ClearDomainEvents() => _events.Clear();

    protected void Raise(IDomainEvent happened) => _events.Add(happened);

    protected void Raise(IOutboxMessage due) => _events.Add(due);
}
