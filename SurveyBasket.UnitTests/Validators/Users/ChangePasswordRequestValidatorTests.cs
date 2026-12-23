using FluentValidation.TestHelper;
using SurveyBasket.API.Contracts.Users.Requests;
using SurveyBasket.API.Contracts.Users.Validators;

namespace SurveyBasket.UnitTests.Validators.Users;

public class ChangePasswordRequestValidatorTests
{
    private readonly ChangePasswordRequestValidator _validator = new();

    [Fact]
    public void Validate_WhenNewPasswordMatchesCurrentPassword_ShouldRejectReuse()
    {
        var request = new ChangePasswordRequest("Abcdef1!", "Abcdef1!");

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.NewPassword).WithErrorCode("NotEqualValidator");
    }

    [Fact]
    public void Validate_WithDifferentValidPassword_ShouldHaveNoErrors()
    {
        var request = new ChangePasswordRequest("Abcdef1!", "Abcdef2!");

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
