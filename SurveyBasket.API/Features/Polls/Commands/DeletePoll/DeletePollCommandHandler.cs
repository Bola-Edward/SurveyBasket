using Microsoft.Extensions.Caching.Hybrid;

namespace SurveyBasket.API.Features.Polls.Commands.DeletePoll;

public sealed class DeletePollCommandHandler(ApplicationDbContext context, HybridCache hybridCache)
    : ICommandHandler<DeletePollCommand, Result>
{
    public async Task<Result> Handle(DeletePollCommand command, CancellationToken cancellationToken = default)
    {
        var poll = await context.polls.SingleOrDefaultAsync(p => p.Id == command.Id, cancellationToken);

        if (poll is null)
            return Result.Failure(PollErrors.NotFound);

        poll.IsDeleted = true;
        poll.DeletedOnUtc = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        await hybridCache.RemoveAsync($"polls:{command.Id}:available-questions", cancellationToken);

        return Result.Success();
    }
}
