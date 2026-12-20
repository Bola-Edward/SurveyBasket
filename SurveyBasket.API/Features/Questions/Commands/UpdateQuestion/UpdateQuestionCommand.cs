namespace SurveyBasket.API.Features.Questions.Commands.UpdateQuestion;

public sealed record UpdateQuestionCommand(
    int PollId,
    int QuestionId,
    string Content,
    IReadOnlyList<string> Answers
) : ICommand<Result>;
