using SurveyBasket.API.Contracts.Common.Requests;

namespace SurveyBasket.API.Contracts.Common.Validators;

public class RequestFiltersValidator : AbstractValidator<RequestFilters>
{
    public RequestFiltersValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100);

        RuleFor(x => x.SearchValue)
            .MaximumLength(100);

        RuleFor(x => x.SortColumn)
            .MaximumLength(50);

        RuleFor(x => x.SortDirection)
            .Must(direction =>
                direction is null ||
                direction.Equals("ASC", StringComparison.OrdinalIgnoreCase) ||
                direction.Equals("DESC", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Sort direction must be ASC or DESC.");
    }
}
