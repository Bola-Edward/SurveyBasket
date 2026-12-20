using Microsoft.Extensions.Caching.Hybrid;

namespace SurveyBasket.API.Features.Polls.Commands.TogglePollPublishStatus;

public sealed class TogglePollPublishStatusCommandHandler(ApplicationDbContext context, HybridCache hybridCache, IBackgroundJobClient backgroundJobs)
    : ICommandHandler<TogglePollPublishStatusCommand, Result>
{
    public async Task<Result> Handle(TogglePollPublishStatusCommand command, CancellationToken cancellationToken = default)
    {
        var poll = await context.polls.SingleOrDefaultAsync(p => p.Id == command.Id, cancellationToken);

        if (poll is null)
            return Result.Failure(PollErrors.NotFound);

        poll.IsPublished = !poll.IsPublished;
        await context.SaveChangesAsync(cancellationToken);

        await hybridCache.RemoveAsync($"polls:{command.Id}:available-questions", cancellationToken);

        if (poll.IsPublished && poll.StartsAt == DateOnly.FromDateTime(DateTime.UtcNow))
        {
            backgroundJobs.Enqueue<INotificationService>(
                service => service.SendNewPollsNotification(command.Id, CancellationToken.None));
        }

        return Result.Success();
    }
}
