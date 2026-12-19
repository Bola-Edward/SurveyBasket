namespace SurveyBasket.API.Features.Polls.Queries.GetCurrentPolls;

public sealed record GetCurrentPollsV1Query : IQuery<IEnumerable<PollResponse>>;
