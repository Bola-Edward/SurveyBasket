
namespace SurveyBasket.API.Contracts.Questions.Validators;

public class QuestionRequestValidator : AbstractValidator<QuestionRequest>
{
    public QuestionRequestValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty()
            .MaximumLength(500);

        RuleForEach(x => x.Answers)
            .NotEmpty()
            .MaximumLength(1000);

        RuleFor(x => x.Answers)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .NotEmpty()
            .Must(answers => answers.Count >= 2)
            .WithMessage("A question must have at least two answers.")
            .Must(answers => answers.Distinct(StringComparer.OrdinalIgnoreCase).Count() == answers.Count)
            .WithMessage("Duplicate answers are not allowed.");

    }
}
