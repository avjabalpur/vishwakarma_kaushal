using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Domain.Tests.Common;

public sealed class ResultTests
{
    private static readonly Error SampleError = Error.Validation("sample.invalid", "Sample is invalid.");

    [Fact]
    public void Success_has_no_error()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
    }

    [Fact]
    public void An_error_converts_to_a_failed_result()
    {
        Result result = SampleError;

        Assert.True(result.IsFailure);
        Assert.Equal(SampleError, result.Error);
    }

    [Fact]
    public void A_value_converts_to_a_successful_typed_result()
    {
        Result<int> result = 42;

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Reading_the_value_of_a_failed_result_throws()
    {
        Result<int> result = SampleError;

        var exception = Assert.Throws<InvalidOperationException>(() => result.Value);
        Assert.Contains("sample.invalid", exception.Message, StringComparison.Ordinal);
    }
}
