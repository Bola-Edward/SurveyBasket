namespace SurveyBasket.API.Features.Polls.Commands.TogglePollPublishStatus;

public sealed record TogglePollPublishStatusCommand(int Id) : ICommand<Result>;
