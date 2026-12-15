using Core.Shared.Http;
using FluentValidation.Results;

namespace UnitTests.Shared.Http;

public sealed class ValidationFilterTests
{
    [Theory]
    [InlineData("Title", "title")]
    [InlineData("PageSize", "pageSize")]
    [InlineData("Items[0].Name", "items[0].name")]
    public void ToCamelCasePath_ConvertsEachSegment(string propertyName, string expected)
    {
        string path = ValidationFilter.ToCamelCasePath(propertyName);

        path.ShouldBe(expected);
    }

    [Fact]
    public void ToErrorDictionary_GroupsMessagesByCamelCaseField()
    {
        var result = new ValidationResult(
        [
            new ValidationFailure("Title", "El título es obligatorio."),
            new ValidationFailure("Title", "El título es obligatorio."),
            new ValidationFailure("PageSize", "Fuera de rango."),
        ]);

        Dictionary<string, string[]> errors = ValidationFilter.ToErrorDictionary(result);

        errors["title"].ShouldBe(["El título es obligatorio."]);
        errors["pageSize"].ShouldBe(["Fuera de rango."]);
    }
}
