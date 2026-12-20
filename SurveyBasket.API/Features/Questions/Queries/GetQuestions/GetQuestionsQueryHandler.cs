using SurveyBasket.API.Contracts.Questions.Responses;

namespace SurveyBasket.API.Features.Questions.Queries.GetQuestions;

public sealed class GetQuestionsQueryHandler(ApplicationDbContext context)
    : IQueryHandler<GetQuestionsQuery, Result<PaginatedList<QuestionResponse>>>
{
    public async Task<Result<PaginatedList<QuestionResponse>>> Handle(GetQuestionsQuery query, CancellationToken cancellationToken = default)
    {
        var pollExists = await context.polls.AnyAsync(p => p.Id == query.PollId, cancellationToken);

        if (!pollExists)
            return Result<PaginatedList<QuestionResponse>>.Failure(QuestionErrors.PollNotFound);

        var filters = query.Filters;
        var questionsQuery = context.Questions
            .Where(q => q.PollId == query.PollId)
            .AsNoTracking();

        var searchValue = filters.SearchValue?.Trim();
        if (!string.IsNullOrEmpty(searchValue))
            questionsQuery = questionsQuery.Where(q => q.Content.Contains(searchValue));

        var descending = string.Equals(filters.SortDirection, "DESC", StringComparison.OrdinalIgnoreCase);
        questionsQuery = filters.SortColumn?.ToLowerInvariant() switch
        {
            "content" => descending
                ? questionsQuery.OrderByDescending(q => q.Content).ThenBy(q => q.Id)
                : questionsQuery.OrderBy(q => q.Content).ThenBy(q => q.Id),

            "id" => descending
                ? questionsQuery.OrderByDescending(q => q.Id)
                : questionsQuery.OrderBy(q => q.Id),

            _ => questionsQuery.OrderBy(q => q.Id)
        };

        var response = await PaginatedList<QuestionResponse>.CreateAsync(
            questionsQuery.ProjectToType<QuestionResponse>(),
            filters.PageNumber,
            filters.PageSize,
            cancellationToken);

        return Result<PaginatedList<QuestionResponse>>.Success(response);
    }
}