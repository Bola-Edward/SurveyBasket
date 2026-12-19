namespace SurveyBasket.API.Features.Polls.Queries.GetPolls;

public sealed record GetPollsQuery : IQuery<IEnumerable<PollResponse>>;
