using Core.Shared;

namespace UnitTests.Shared;

public sealed class EntityTests
{
    private sealed record SomethingHappened(int Value) : IDomainEvent;

    private sealed class Sample : Entity
    {
        public void DoSomething(int value) => Raise(new SomethingHappened(value));
    }

    [Fact]
    public void Id_IsVersion7Guid()
    {
        var entity = new Sample();

        entity.Id.Version.ShouldBe(7);
    }

    [Fact]
    public void Raise_AddsDomainEvent_AndClearRemovesIt()
    {
        var entity = new Sample();

        entity.DoSomething(1);

        entity.DomainEvents.ShouldHaveSingleItem().ShouldBe(new SomethingHappened(1));
        entity.ClearDomainEvents();
        entity.DomainEvents.ShouldBeEmpty();
    }
}
