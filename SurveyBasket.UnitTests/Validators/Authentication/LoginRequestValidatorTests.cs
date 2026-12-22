using FluentValidation.TestHelper;
using SurveyBasket.API.Contracts.Authentication.Requests;
using SurveyBasket.API.Contracts.Authentication.Validators;

namespace SurveyBasket.UnitTests.Validators.Authentication;

public class LoginRequestValidatorTests
{
    private readonly LoginRequestValidator _validator = new();

    [Fact]
    public void Validate_WithValidEmailAndSimplePassword_ShouldHaveNoErrors()
    {
        var request = new LoginRequest("sara@example.com", "abc");

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Validate_WithMissingCredentials_ShouldRequireEmailAndPassword(string? missingValue)
    {
        var request = new LoginRequest(missingValue!, missingValue!);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Email).WithErrorCode("NotEmptyValidator");
        result.ShouldHaveValidationErrorFor(x => x.Password).WithErrorCode("NotEmptyValidator");
    }

    [Fact]
    public void Validate_WithEmailMissingAtSign_ShouldHaveEmailError()
    {
        var request = new LoginRequest("sara.example.com", "abc");

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Email);
    }
}
