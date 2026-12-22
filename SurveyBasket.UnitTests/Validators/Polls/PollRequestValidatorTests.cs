using FluentValidation.TestHelper;
using SurveyBasket.API.Contracts.Polls.Requests;
using SurveyBasket.API.Contracts.Polls.Validators;

namespace SurveyBasket.UnitTests.Validators.Polls;

public class PollRequestValidatorTests
{
    private readonly PollRequestValidator _validator = new();
    private readonly DateOnly _today = DateOnly.FromDateTime(DateTime.UtcNow);
    private readonly PollRequest _validRequest;

    public PollRequestValidatorTests()
    {
        _validRequest = new PollRequest(
            "Football Survey",
            "Survey about football preferences",
            _today.AddDays(1),
            _today.AddDays(10));
    }

    [Fact]
    public void Validate_WithValidRequest_ShouldNotHaveValidationErrors()
    {
        // Act
        var result = _validator.TestValidate(_validRequest);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("AB")]
    public void Validate_WithInvalidTitle_ShouldHaveValidationError(string title)
    {
        // Arrange
        var request = _validRequest with { Title = title };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(100)]
    public void Validate_WithValidTitleLength_ShouldNotHaveTitleError(int length)
    {
        // Arrange
        var request = _validRequest with { Title = new string('A', length) };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void Validate_WithTitleAboveMaximumLength_ShouldHaveTitleError()
    {
        // Arrange
        var request = _validRequest with { Title = new string('A', 101) };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void Validate_WithWhitespaceSummary_ShouldHaveSummaryError()
    {
        // Arrange
        var request = _validRequest with { Summary = "   " };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Summary);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(1001)]
    public void Validate_WithInvalidSummaryLength_ShouldHaveSummaryError(int length)
    {
        // Arrange
        var request = _validRequest with { Summary = new string('A', length) };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Summary);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(1000)]
    public void Validate_WithValidSummaryLength_ShouldNotHaveSummaryError(int length)
    {
        // Arrange
        var request = _validRequest with { Summary = new string('A', length) };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.Summary);
    }

    [Fact]
    public void Validate_WithPastStartDate_ShouldHaveStartDateError()
    {
        // Arrange
        var request = _validRequest with { StartsAt = _today.AddDays(-1) };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.StartsAt);
    }

    [Fact]
    public void Validate_WithStartDateToday_ShouldNotHaveStartDateError()
    {
        // Arrange
        var request = _validRequest with { StartsAt = _today };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.StartsAt);
    }

    [Fact]
    public void Validate_WithEndDateBeforeStartDate_ShouldHaveEndDateError()
    {
        // Arrange
        var request = _validRequest with
        {
            StartsAt = _today.AddDays(5),
            EndsAt = _today.AddDays(4)
        };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.EndsAt);
    }

    [Fact]
    public void Validate_WithSameStartAndEndDate_ShouldNotHaveEndDateError()
    {
        // Arrange
        var date = _today.AddDays(5);
        var request = _validRequest with { StartsAt = date, EndsAt = date };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.EndsAt);
    }
}
