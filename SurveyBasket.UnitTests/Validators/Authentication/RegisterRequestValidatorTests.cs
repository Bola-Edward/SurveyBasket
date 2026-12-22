using FluentValidation.TestHelper;
using SurveyBasket.API.Contracts.Authentication.Requests;
using SurveyBasket.API.Contracts.Authentication.Validators;

namespace SurveyBasket.UnitTests.Validators.Authentication;

public class RegisterRequestValidatorTests
{
    private readonly RegisterRequestValidator _validator = new();
    private readonly RegisterRequest _request = new()
    {
        FirstName = "Sara",
        LastName = "Ali",
        Email = "sara@example.com",
        Password = "Abcdef1!"
    };

    [Fact]
    public void Validate_WithValidRequestAndEightCharacterPassword_ShouldHaveNoErrors()
    {
        var result = _validator.TestValidate(_request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_WithMissingFields_ShouldRequireAllFourFields()
    {
        var result = _validator.TestValidate(new RegisterRequest());

        result.ShouldHaveValidationErrorFor(x => x.FirstName);
        result.ShouldHaveValidationErrorFor(x => x.LastName);
        result.ShouldHaveValidationErrorFor(x => x.Email);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void Validate_WithEmailMissingAtSign_ShouldHaveEmailError()
    {
        _request.Email = "sara.example.com";

        var result = _validator.TestValidate(_request);

        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Theory]
    [InlineData("Abcde1!")]  // Seven characters
    [InlineData("abcdef1!")] // No uppercase letter
    [InlineData("ABCDEF1!")] // No lowercase letter
    [InlineData("Abcdefg!")] // No digit
    [InlineData("Abcdef12")] // No special character
    public void Validate_WithInvalidPassword_ShouldHavePasswordError(string password)
    {
        _request.Password = password;

        var result = _validator.TestValidate(_request);

        result.ShouldHaveValidationErrorFor(x => x.Password);
    }
}
