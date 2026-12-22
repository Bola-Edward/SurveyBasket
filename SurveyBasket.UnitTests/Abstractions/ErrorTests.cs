using SurveyBasket.API.Abstractions;

namespace SurveyBasket.UnitTests.Abstractions;

public class ErrorTests
{
    [Fact]
    public void None_WhenAccessed_HasNoStatusCode()
    {
        // Act
        var error = Error.None;

        // Assert
        Assert.NotNull(error);
        Assert.Null(error.StatusCode);
    }
}
