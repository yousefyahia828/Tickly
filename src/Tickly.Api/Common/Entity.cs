namespace Tickly.Api.Common;

public abstract class Entity : IEquatable<Entity>
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public Guid Id { get; init; }

    public IReadOnlyList<IDomainEvent> DomainEvents => [.. _domainEvents];

    public void Raise(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    public static bool operator ==(Entity right, Entity left)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Entity right, Entity left)
    {
        return !(right == left);
    }

    public bool Equals(Entity? other)
    {
        if (other is null) return false;

        if (GetType() != other.GetType()) return false;

        return Id == other.Id;
    }

    public override bool Equals(object? obj)
    {
        if (obj is null) return false;

        if (obj is not Entity other) return false;

        if (GetType() != other.GetType()) return false;

        return Id == other.Id;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Id);
    }
}
