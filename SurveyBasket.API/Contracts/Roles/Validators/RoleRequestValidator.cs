using SurveyBasket.API.Contracts.Roles.Requests;

namespace SurveyBasket.API.Contracts.Roles.Validators;

public class RoleRequestValidator : AbstractValidator<RoleRequest>
{
    public RoleRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(256);

        RuleFor(x => x.Permissions)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .NotEmpty()
            .Must(permissions => permissions.Distinct().Count() == permissions.Count())
            .WithMessage("Duplicate permissions are not allowed.");

        RuleForEach(x => x.Permissions)
            .Must(permission => DefaultPermissions.GetAllPermissions().Contains(permission))
            .WithMessage("Invalid permission.");
    }
}