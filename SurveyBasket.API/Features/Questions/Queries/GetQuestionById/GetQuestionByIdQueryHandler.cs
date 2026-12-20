using SurveyBasket.API.Contracts.Questions.Responses;

namespace SurveyBasket.API.Features.Questions.Queries.GetQuestionById;

public sealed class GetQuestionByIdQueryHandler(ApplicationDbContext context)
    : IQueryHandler<GetQuestionByIdQuery, Result<QuestionResponse>>
{
    public async Task<Result<QuestionResponse>> Handle(GetQuestionByIdQuery query, CancellationToken cancellationToken = default)
    {
        var question = await context.Questions
            .AsNoTracking()
            .Where(q => q.PollId == query.PollId && q.Id == query.QuestionId && !q.Poll.IsDeleted)
            .ProjectToType<QuestionResponse>()
            .SingleOrDefaultAsync(cancellationToken);

        if (question is null)
            return Result<QuestionResponse>.Failure(QuestionErrors.NotFound);

        return Result<QuestionResponse>.Success(question);
    }
}
