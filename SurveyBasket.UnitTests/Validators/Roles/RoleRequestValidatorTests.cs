using FluentValidation.TestHelper;
using SurveyBasket.API.Abstractions.Constants;
using SurveyBasket.API.Contracts.Roles.Requests;
using SurveyBasket.API.Contracts.Roles.Validators;

namespace SurveyBasket.UnitTests.Validators.Roles;

public class RoleRequestValidatorTests
{
    private readonly RoleRequestValidator _validator = new();

    [Fact]
    public void Validate_WithDistinctKnownPermissions_ShouldHaveNoErrors()
    {
        var request = new RoleRequest("Editor", [DefaultPermissions.PollsRead, DefaultPermissions.PollsCreate]);

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_WithDuplicatePermissions_ShouldRejectDuplicates()
    {
        var request = new RoleRequest("Editor", [DefaultPermissions.PollsRead, DefaultPermissions.PollsRead]);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Permissions).WithErrorCode("PredicateValidator");
    }

    [Fact]
    public void Validate_WithUnknownPermission_ShouldIdentifyInvalidPermission()
    {
        var request = new RoleRequest("Editor", [DefaultPermissions.PollsRead, "unknown:permission"]);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor("Permissions[1]");
    }

    [Fact]
    public void Validate_WithEmptyPermissions_ShouldRequirePermissions()
    {
        var request = new RoleRequest("Editor", []);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Permissions).WithErrorCode("NotEmptyValidator");
    }

    [Fact]
    public void Validate_WithNullPermissions_ShouldRequirePermissions()
    {
        var request = new RoleRequest("Editor", null!);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Permissions).WithErrorCode("NotNullValidator");
    }
}
