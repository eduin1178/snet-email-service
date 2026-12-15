using Core.Modules.Samples;
using Core.Shared.Http;
using Core.Shared.Pagination;

namespace UnitTests.Shared.Http;

public sealed class SchemaNamesTests
{
    [Fact]
    public void For_NestedType_PrefixesDeclaringType()
    {
        SchemaNames.For(typeof(CreateNote.Request)).ShouldBe("CreateNoteRequest");
    }

    [Fact]
    public void For_GenericType_JoinsArgumentsWithOf()
    {
        SchemaNames.For(typeof(CursorPage<ListNotes.Item>)).ShouldBe("CursorPageOfListNotesItem");
    }
}
