using DddTemplate.UnitTests.Infrastructure.Domain;
using Xunit;

namespace DddTemplate.UnitTests.Domain;

public sealed class EntityTests
{
    [Fact]
    public void NewEntityGetsAVersion7Identity()
    {
        var entity = new ProbeEntity();

        Assert.Equal(7, entity.Id.Version);
    }

    [Fact]
    public void NewEntitiesGetDistinctIdentities()
    {
        Assert.NotEqual(new ProbeEntity().Id, new ProbeEntity().Id);
    }

    [Fact]
    public void EntitiesOfTheSameTypeWithTheSameIdentityAreEqual()
    {
        var original = new ProbeEntity { Name = "original" };
        var copy = new ProbeEntity(original.Id) { Name = "copy" };

        Assert.True(original.Equals(copy));
        Assert.True(original == copy);
        Assert.False(original != copy);
        Assert.Equal(original.GetHashCode(), copy.GetHashCode());
    }

    [Fact]
    public void EntitiesWithDifferentIdentitiesAreNotEqual()
    {
        var first = new ProbeEntity();
        var second = new ProbeEntity();

        Assert.False(first.Equals(second));
        Assert.True(first != second);
    }

    [Fact]
    public void EntitiesOfDifferentTypesWithTheSameIdentityAreNotEqual()
    {
        var entity = new ProbeEntity();
        var other = new OtherProbeEntity(entity.Id);

        Assert.False(entity.Equals(other));
        Assert.False(entity == other);
    }

    [Fact]
    public void EntityIsNotEqualToNull()
    {
        var entity = new ProbeEntity();

        Assert.False(entity.Equals(null));
        Assert.False(entity == null);
        Assert.True(entity != null);
    }

    [Fact]
    public void HashedCollectionsFindAnEntityAfterItsStateChanges()
    {
        var entity = new ProbeEntity { Name = "before" };
        var set = new HashSet<ProbeEntity> { entity };

        entity.Name = "after";

        Assert.Contains(entity, set);
        Assert.Contains(new ProbeEntity(entity.Id), set);
    }

    [Fact]
    public void EmptyIdentityIsRejected()
    {
        var exception = Assert.Throws<ArgumentException>(() => new ProbeEntity(Guid.Empty));

        Assert.Equal("id", exception.ParamName);
    }

    [Fact]
    public void NewAggregateStartsAtVersionZero()
    {
        Assert.Equal(0, new ProbeAggregate().Version);
    }
}
