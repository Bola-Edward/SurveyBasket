namespace SurveyBasket.API.Features.Polls.Queries.GetPollById;

public sealed record GetPollByIdQuery(int Id) : IQuery<Result<PollResponse>>;
