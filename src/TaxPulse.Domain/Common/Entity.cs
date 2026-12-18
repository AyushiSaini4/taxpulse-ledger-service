namespace TaxPulse.Domain.Common;

public abstract class Entity : IEquatable<Entity>
{
    protected Entity(Guid id) => Id = id;

    protected Entity() { }

    public Guid Id { get; protected set; }

    /// <summary>
    /// EF Core optimistic-concurrency token (rowversion / xmin depending on provider).
    /// Mutated automatically by the database on every UPDATE.
    /// </summary>
    public byte[] RowVersion { get; protected set; } = Array.Empty<byte>();

    public bool Equals(Entity? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (GetType() != other.GetType()) return false;
        return Id == other.Id;
    }

    public override bool Equals(object? obj) => Equals(obj as Entity);

    public override int GetHashCode() => (GetType(), Id).GetHashCode();

    public static bool operator ==(Entity? left, Entity? right) =>
        left is null ? right is null : left.Equals(right);

    public static bool operator !=(Entity? left, Entity? right) => !(left == right);
}
