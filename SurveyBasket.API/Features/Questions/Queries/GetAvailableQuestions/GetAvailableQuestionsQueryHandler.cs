using Microsoft.Extensions.Caching.Hybrid;
using SurveyBasket.API.Contracts.Question.Responses;
using SurveyBasket.API.Features.Polls.Queries.GetCurrentPolls;

namespace SurveyBasket.API.Features.Questions.Queries.GetAvailableQuestions;

public sealed class GetAvailableQuestionsQueryHandler(ApplicationDbContext context, HybridCache hybridCache)
    : IQueryHandler<GetAvailableQuestionsQuery, Result<IEnumerable<QuestionResponse>>>
{
    public async Task<Result<IEnumerable<QuestionResponse>>> Handle(GetAvailableQuestionsQuery query, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var pollIsAvailable = await context.polls
            .CurrentOn(today)
            .AnyAsync(p => p.Id == query.PollId, cancellationToken);

        if (!pollIsAvailable)
            return Result<IEnumerable<QuestionResponse>>.Failure(PollErrors.NotFound);

        var cacheKey = $"polls:{query.PollId}:available-questions";
        var questions = await hybridCache.GetOrCreateAsync(cacheKey,
            async token => await context.Questions
                .AsNoTracking()
                .Where(q => q.PollId == query.PollId)
                .ProjectToType<QuestionResponse>()
                .ToListAsync(token),
            cancellationToken: cancellationToken);

        return Result<IEnumerable<QuestionResponse>>.Success(questions);
    }

}
