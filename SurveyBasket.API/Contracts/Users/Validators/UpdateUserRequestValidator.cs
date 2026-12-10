namespace SurveyBasket.API.Contracts.Users.Validators;

using FluentValidation;

public class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.LastName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(256);

        RuleFor(x => x.Roles)
            .Must(roles => roles is null || roles.Distinct(StringComparer.OrdinalIgnoreCase).Count() == roles.Count())
            .WithMessage("Duplicate roles are not allowed.");
    }
}
