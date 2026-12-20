namespace SurveyBasket.API.Features.Questions.Commands.ToggleQuestionStatus;

public sealed record ToggleQuestionStatusCommand(int PollId, int QuestionId) : ICommand<Result>;
