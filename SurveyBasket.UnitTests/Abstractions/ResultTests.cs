using SurveyBasket.API.Abstractions;

namespace SurveyBasket.UnitTests.Abstractions;

public class ResultTests
{
    [Fact]
    public void Success_WhenCalled_ReturnsSuccessfulResult()
    {
        // Act
        var result = Result.Success();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(Error.None, result.Error);
    }

    [Fact]
    public void Failure_WithValidError_ReturnsFailedResult()
    {
        // Arrange
        var error = new Error("Poll.NotFound", "Poll was not found", 404);

        // Act
        var result = Result.Failure(error);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
    }

    [Fact]
    public void GenericFailure_WithValidError_ReturnsFailedResult()
    {
        // Arrange
        var error = new Error("Poll.NotFound", "Poll was not found", 404);

        // Act
        var result = Result<int>.Failure(error);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(20)]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(100)]
    [InlineData(500)]
    [InlineData(1000)]
    public void Success_WithValidValue_ReturnsProvidedValue(int value)
    {
        // Act
        var result = Result<int>.Success(value);

        // Assert
        Assert.Equal(value, result.Value);
    }

    [Fact]
    public void Success_WithEmptyString_ReturnsEmptyString()
    {
        // Arrange
        var value = string.Empty;

        // Act
        var result = Result<string>.Success(value);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value);
    }

    [Fact]
    public void Success_WithEmptyList_ReturnsEmptyList()
    {
        // Arrange
        var numbers = new List<int>();

        // Act
        var result = Result<List<int>>.Success(numbers);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value);
    }

    [Fact]
    public void Success_WithList_ReturnsProvidedElements()
    {
        // Arrange
        var numbers = new List<int> { 10, 20, 30 };

        // Act
        var result = Result<List<int>>.Success(numbers);

        // Assert
        Assert.Equal(new[] { 10, 20, 30 }, result.Value);
    }

    [Fact]
    public void Failure_WithNullError_ThrowsArgumentNullException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentNullException>(() => Result.Failure(null!));

        Assert.Equal("error", exception.ParamName);
    }

    [Fact]
    public void Failure_WithNoError_ThrowsArgumentException()
    {
        // Arrange
        var error = Error.None;

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Result.Failure(error));

        Assert.Equal("error", exception.ParamName);
    }

    [Fact]
    public void Success_WithNullValue_ThrowsArgumentNullException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentNullException>(() => Result<string?>.Success(null));

        Assert.Equal("value", exception.ParamName);
    }

    [Fact]
    public void Value_WhenResultIsFailure_ThrowsInvalidOperationException()
    {
        // Arrange
        var error = new Error("Poll.NotFound", "Poll was not found", 404);
        var result = Result<int>.Failure(error);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
        {
            _ = result.Value;
        });
    }
}
