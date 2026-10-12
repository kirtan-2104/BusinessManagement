using BusinessManagement.SharedKernel.Domain;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.SharedKernel;

// Concrete test entity for testing Entity<TId>
public class TestEntity : Entity<Guid>
{
    public TestEntity(Guid id) : base(id) { }

    public void DoSomethingAndRaiseEvent()
    {
        RaiseDomainEvent(new TestDomainEvent(Id));
    }
}

public record TestDomainEvent(Guid AggregateId) : DomainEvent;

public class EntityTests
{
    [Fact]
    public void Equality_WhenSameId_ShouldBeEqual()
    {
        // Arrange
        var id = Guid.NewGuid();
        var entity1 = new TestEntity(id);
        var entity2 = new TestEntity(id);

        // Assert
        entity1.Should().Be(entity2);
        (entity1 == entity2).Should().BeTrue();
    }

    [Fact]
    public void Equality_WhenDifferentId_ShouldNotBeEqual()
    {
        // Arrange
        var entity1 = new TestEntity(Guid.NewGuid());
        var entity2 = new TestEntity(Guid.NewGuid());

        // Assert
        entity1.Should().NotBe(entity2);
        (entity1 != entity2).Should().BeTrue();
    }

    [Fact]
    public void DomainEvents_WhenRaised_ShouldBeInEventsListAndClearedOnRequest()
    {
        // Arrange
        var entity = new TestEntity(Guid.NewGuid());

        // Act
        entity.DoSomethingAndRaiseEvent();

        // Assert
        entity.DomainEvents.Should().HaveCount(1);
        entity.DomainEvents[0].Should().BeOfType<TestDomainEvent>();

        // Act - Clear
        entity.ClearDomainEvents();

        // Assert
        entity.DomainEvents.Should().BeEmpty();
    }
}
