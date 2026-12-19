namespace SurveyBasket.API.Features.Polls.Queries.GetCurrentPolls;

public sealed class GetCurrentPollsV1QueryHandler(ApplicationDbContext context)
    : IQueryHandler<GetCurrentPollsV1Query, IEnumerable<PollResponse>>
{
    public async Task<IEnumerable<PollResponse>> Handle(GetCurrentPollsV1Query query, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var polls = await context.polls
            .CurrentOn(today)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return polls.Adapt<List<PollResponse>>();
    }
}
