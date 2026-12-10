namespace SurveyBasket.API.Contracts.Users.Validators;

public class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.LastName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();

        RuleFor(x => x.Password)
            .NotEmpty()
            .Matches(RegexPatterns.Password)
            .WithMessage("Password should be at least 8 characters and contain lowercase, uppercase, and non-alphanumeric characters.");

        RuleFor(x => x.Roles)
            .Must(roles => roles is null || roles.Distinct(StringComparer.OrdinalIgnoreCase).Count() == roles.Count())
            .WithMessage("Duplicate roles are not allowed.");
    }
}
