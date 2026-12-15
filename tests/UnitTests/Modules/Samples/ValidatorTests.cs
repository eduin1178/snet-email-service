using Core.Modules.Samples;
using Core.Shared.Pagination;

namespace UnitTests.Modules.Samples;

public sealed class ValidatorTests
{
    [Fact]
    public void CreateNoteValidator_WithValidTitle_IsValid()
    {
        var result = new CreateNote.Validator().Validate(new CreateNote.Request("Nota"));

        result.IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void CreateNoteValidator_WithoutTitle_FailsOnTitle(string? title)
    {
        var result = new CreateNote.Validator().Validate(new CreateNote.Request(title!));

        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreateNote.Request.Title));
    }

    [Fact]
    public void CreateNoteValidator_WithTooLongTitle_FailsOnTitle()
    {
        var request = new CreateNote.Request(new string('x', Note.TitleMaxLength + 1));

        var result = new CreateNote.Validator().Validate(request);

        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreateNote.Request.Title));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(CursorPageRequest.MaxPageSize + 1)]
    public void ListNotesValidator_WithPageSizeOutOfRange_FailsOnPageSize(int pageSize)
    {
        var result = new ListNotes.Validator().Validate(new ListNotes.Request(null, pageSize));

        result.Errors.ShouldContain(e => e.PropertyName == nameof(ListNotes.Request.PageSize));
    }

    [Fact]
    public void ListNotesValidator_WithoutPageSize_IsValid()
    {
        var result = new ListNotes.Validator().Validate(new ListNotes.Request(null, null));

        result.IsValid.ShouldBeTrue();
    }
}
