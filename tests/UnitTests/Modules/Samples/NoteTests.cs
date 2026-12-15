using Core.Modules.Samples;

namespace UnitTests.Modules.Samples;

public sealed class NoteTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithValidTitle_TrimsAndRaisesEvent()
    {
        var result = Note.Create("  Mi nota  ");

        result.IsSuccess.ShouldBeTrue();
        result.Value.Title.ShouldBe("Mi nota");
        result.Value.ProcessedAt.ShouldBeNull();
        result.Value.DomainEvents.ShouldHaveSingleItem()
            .ShouldBe(new NoteCreatedDomainEvent(result.Value.Id));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankTitle_ReturnsTitleRequired(string title)
    {
        var result = Note.Create(title);

        result.Error.ShouldBe(NoteErrors.TitleRequired);
    }

    [Fact]
    public void Create_WithTooLongTitle_ReturnsTitleTooLong()
    {
        var result = Note.Create(new string('x', Note.TitleMaxLength + 1));

        result.Error.ShouldBe(NoteErrors.TitleTooLong);
    }

    [Fact]
    public void MarkProcessed_WhenPending_SetsProcessedAt()
    {
        var note = Note.Create("Nota").Value;

        var result = note.MarkProcessed(Now);

        result.IsSuccess.ShouldBeTrue();
        note.ProcessedAt.ShouldBe(Now);
    }

    [Fact]
    public void MarkProcessed_WhenAlreadyProcessed_ReturnsAlreadyProcessed()
    {
        var note = Note.Create("Nota").Value;
        note.MarkProcessed(Now);

        var result = note.MarkProcessed(Now.AddMinutes(1));

        result.Error.ShouldBe(NoteErrors.AlreadyProcessed);
        note.ProcessedAt.ShouldBe(Now);
    }
}
