namespace SurveyBasket.API.Features.Polls.Commands.UpdatePoll;

public sealed record UpdatePollCommand(
    int Id,
    string Title,
    string Summary,
    DateOnly StartsAt,
    DateOnly EndsAt
) : ICommand<Result>;
