using SurveyBasket.API.Contracts.Question.Responses;

namespace SurveyBasket.API.Features.Questions.Queries.GetAvailableQuestions;

public sealed record GetAvailableQuestionsQuery(int PollId)
    : IQuery<Result<IEnumerable<QuestionResponse>>>;
