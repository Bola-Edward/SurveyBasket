namespace SurveyBasket.API.Features.Polls.Commands.CreatePoll;

public sealed class CreatePollCommandHandler(ApplicationDbContext context)
    : ICommandHandler<CreatePollCommand, Result<PollResponse>>
{
    public async Task<Result<PollResponse>> Handle(CreatePollCommand command, CancellationToken cancellationToken = default)
    {
        var titleExists = await context.polls
            .AnyAsync(p => p.Title == command.Title, cancellationToken);

        if (titleExists)
            return Result<PollResponse>.Failure(PollErrors.DuplicateTitle);

        var poll = command.Adapt<Poll>();
        await context.polls.AddAsync(poll, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return Result<PollResponse>.Success(poll.Adapt<PollResponse>());
    }
}
