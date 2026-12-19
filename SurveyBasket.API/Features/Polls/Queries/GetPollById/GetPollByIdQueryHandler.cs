namespace SurveyBasket.API.Features.Polls.Queries.GetPollById;

public sealed class GetPollByIdQueryHandler(ApplicationDbContext context)
    : IQueryHandler<GetPollByIdQuery, Result<PollResponse>>
{
    public async Task<Result<PollResponse>> Handle(GetPollByIdQuery query, CancellationToken cancellationToken = default)
    {
        var poll = await context.polls
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == query.Id, cancellationToken);

        if (poll is null)
            return Result<PollResponse>.Failure(PollErrors.NotFound);

        return Result<PollResponse>.Success(poll.Adapt<PollResponse>());
    }
}
