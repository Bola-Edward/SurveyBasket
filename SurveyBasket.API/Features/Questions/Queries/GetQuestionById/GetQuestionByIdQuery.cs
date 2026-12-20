using SurveyBasket.API.Contracts.Questions.Responses;

namespace SurveyBasket.API.Features.Questions.Queries.GetQuestionById;

public sealed record GetQuestionByIdQuery(int PollId, int QuestionId)
    : IQuery<Result<QuestionResponse>>;
