namespace SurveyBasket.API.Features.Polls.Commands.DeletePoll;

public sealed record DeletePollCommand(int Id) : ICommand<Result>;
