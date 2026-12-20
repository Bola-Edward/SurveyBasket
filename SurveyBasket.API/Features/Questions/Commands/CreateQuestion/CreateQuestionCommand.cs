using SurveyBasket.API.Contracts.Questions.Responses;

namespace SurveyBasket.API.Features.Questions.Commands.CreateQuestion;

public sealed record CreateQuestionCommand(int PollId, string Content, IReadOnlyList<string> Answers)
    : ICommand<Result<QuestionResponse>>;
