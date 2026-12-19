namespace SurveyBasket.API.Features.Polls.Queries.GetCurrentPolls;

public sealed class GetCurrentPollsV2QueryHandler(ApplicationDbContext context)
    : IQueryHandler<GetCurrentPollsV2Query, IEnumerable<PollResponseV2>>
{
    public async Task<IEnumerable<PollResponseV2>> Handle(GetCurrentPollsV2Query query, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var polls = await context.polls
            .CurrentOn(today)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return polls.Adapt<List<PollResponseV2>>();
    }
}
