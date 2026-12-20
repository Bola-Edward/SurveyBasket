using SurveyBasket.API.Contracts.Common.Requests;
using SurveyBasket.API.Contracts.Questions.Responses;

namespace SurveyBasket.API.Features.Questions.Queries.GetQuestions;

public sealed record GetQuestionsQuery(int PollId, RequestFilters Filters)
    : IQuery<Result<PaginatedList<QuestionResponse>>>;
