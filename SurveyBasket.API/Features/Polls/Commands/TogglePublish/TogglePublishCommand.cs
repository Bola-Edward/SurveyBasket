namespace SurveyBasket.API.Features.Polls.Commands.TogglePublish;

public sealed record TogglePublishCommand(int Id) : ICommand<Result>;
