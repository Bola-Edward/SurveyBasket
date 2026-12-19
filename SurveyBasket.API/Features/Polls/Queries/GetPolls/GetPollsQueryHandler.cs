namespace SurveyBasket.API.Features.Polls.Queries.GetPolls;

public sealed class GetPollsQueryHandler(ApplicationDbContext context)
    : IQueryHandler<GetPollsQuery, IEnumerable<PollResponse>>
{
    public async Task<IEnumerable<PollResponse>> Handle(GetPollsQuery query, CancellationToken cancellationToken = default)
    {
        var polls = await context.polls
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return polls.Adapt<IEnumerable<PollResponse>>();
    }
}
