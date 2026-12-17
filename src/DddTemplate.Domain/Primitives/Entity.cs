namespace DddTemplate.Domain.Primitives;

/// <summary>
/// An object defined by its identity. The domain assigns the identity at construction as a version 7 GUID
/// (time-ordered, so it indexes well as a primary key), so an entity is never transient: its equality and hash
/// code hold from the moment it exists, and the database never generates keys.
/// </summary>
public abstract class Entity : IEquatable<Entity>
{
    protected Entity()
        : this(Guid.CreateVersion7())
    {
    }

    /// <summary>
    /// Creates an entity whose identity was assigned elsewhere, such as one imported from another system.
    /// Prefer the parameterless constructor, which assigns a new version 7 GUID.
    /// </summary>
    protected Entity(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("An entity identity cannot be empty.", nameof(id));
        }

        Id = id;
    }

    public Guid Id { get; private init; }

    public bool Equals(Entity? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        // Direct GetType() comparison assumes EF Core lazy-loading proxies are not enabled.
        return GetType() == other.GetType() && Id == other.Id;
    }

    public override bool Equals(object? obj) => obj is Entity other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    public static bool operator ==(Entity? left, Entity? right) => Equals(left, right);

    public static bool operator !=(Entity? left, Entity? right) => !Equals(left, right);
}
