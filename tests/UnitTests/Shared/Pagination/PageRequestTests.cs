using Core.Shared.Pagination;

namespace UnitTests.Shared.Pagination;

public sealed class PageRequestTests
{
    [Theory]
    [InlineData(null, CursorPageRequest.DefaultPageSize)]
    [InlineData(0, 1)]
    [InlineData(50, 50)]
    [InlineData(1000, CursorPageRequest.MaxPageSize)]
    public void CursorPageRequest_Size_IsClamped(int? pageSize, int expected)
    {
        new CursorPageRequest(null, pageSize).Size.ShouldBe(expected);
    }

    [Fact]
    public void PageRequest_Number_IsAtLeastOne()
    {
        new PageRequest(-3, 10).Number.ShouldBe(1);
    }

    [Fact]
    public void PagedList_TotalPages_RoundsUp()
    {
        new PagedList<int>([], 1, 20, 41).TotalPages.ShouldBe(3);
    }
}
