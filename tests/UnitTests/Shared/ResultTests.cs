using Core.Shared;

namespace UnitTests.Shared;

public sealed class ResultTests
{
    private static readonly Error SomeError = Error.Conflict("tests.some.conflict", "Conflicto de prueba.");

    [Fact]
    public void Success_HasNoError()
    {
        var result = Result.Success();

        result.IsSuccess.ShouldBeTrue();
        result.IsFailure.ShouldBeFalse();
        result.Error.ShouldBe(Error.None);
    }

    [Fact]
    public void ImplicitConversion_FromError_IsFailure()
    {
        Result result = SomeError;

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(SomeError);
    }

    [Fact]
    public void ImplicitConversion_FromValue_IsSuccessWithValue()
    {
        Result<int> result = 42;

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(42);
    }

    [Fact]
    public void Value_WhenFailure_Throws()
    {
        Result<int> result = SomeError;

        Should.Throw<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Failure_WithNone_Throws()
    {
        Should.Throw<ArgumentException>(() => Result.Failure(Error.None));
    }

    [Theory]
    [InlineData(ErrorType.Validation, 400)]
    [InlineData(ErrorType.Unauthorized, 401)]
    [InlineData(ErrorType.Forbidden, 403)]
    [InlineData(ErrorType.NotFound, 404)]
    [InlineData(ErrorType.Conflict, 409)]
    [InlineData(ErrorType.Failure, 500)]
    public void StatusCodeFor_MapsErrorTypeToHttpStatus(ErrorType type, int expected)
    {
        int status = Core.Shared.Http.ResultHttpExtensions.StatusCodeFor(type);

        status.ShouldBe(expected);
    }
}
