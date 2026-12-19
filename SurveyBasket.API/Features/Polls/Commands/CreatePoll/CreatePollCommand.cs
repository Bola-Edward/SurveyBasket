namespace SurveyBasket.API.Features.Polls.Commands.CreatePoll;

public sealed record CreatePollCommand(
    string Title,
    string Summary,
    DateOnly StartsAt,
    DateOnly EndsAt
) : ICommand<Result<PollResponse>>;
