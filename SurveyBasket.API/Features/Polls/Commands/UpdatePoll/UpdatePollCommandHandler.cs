using Microsoft.Extensions.Caching.Hybrid;

namespace SurveyBasket.API.Features.Polls.Commands.UpdatePoll;

public sealed class UpdatePollCommandHandler(ApplicationDbContext context, HybridCache hybridCache)
    : ICommandHandler<UpdatePollCommand, Result>
{
    public async Task<Result> Handle(UpdatePollCommand command, CancellationToken cancellationToken = default)
    {
        var poll = await context.polls.SingleOrDefaultAsync(p => p.Id == command.Id, cancellationToken);

        if (poll is null)
            return Result.Failure(PollErrors.NotFound);

        var titleExists = await context.polls.AnyAsync(
            p => p.Title == command.Title && p.Id != command.Id, cancellationToken);

        if (titleExists)
            return Result.Failure(PollErrors.DuplicateTitle);

        poll.Title = command.Title;
        poll.Summary = command.Summary;
        poll.StartsAt = command.StartsAt;
        poll.EndsAt = command.EndsAt;

        await context.SaveChangesAsync(cancellationToken);
        await hybridCache.RemoveAsync($"polls:{command.Id}:available-questions", cancellationToken);

        return Result.Success();
    }
}
