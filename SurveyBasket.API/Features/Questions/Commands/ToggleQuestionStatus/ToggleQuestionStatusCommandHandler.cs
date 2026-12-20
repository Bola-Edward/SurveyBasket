using Microsoft.Extensions.Caching.Hybrid;

namespace SurveyBasket.API.Features.Questions.Commands.ToggleQuestionStatus;

public sealed class ToggleQuestionStatusCommandHandler(ApplicationDbContext context, HybridCache hybridCache)
    : ICommandHandler<ToggleQuestionStatusCommand, Result>
{
    public async Task<Result> Handle(ToggleQuestionStatusCommand command, CancellationToken cancellationToken = default)
    {
        // Include inactive questions without allowing changes to soft-deleted polls.
        var question = await context.Questions
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(q => q.PollId == command.PollId &&
                q.Id == command.QuestionId && !q.Poll.IsDeleted, cancellationToken);

        if (question is null)
            return Result.Failure(QuestionErrors.NotFound);

        if (!question.IsActive)
        {
            var duplicate = await context.Questions.AnyAsync(q =>
                q.PollId == command.PollId && q.Id != command.QuestionId &&
                q.Content == question.Content, cancellationToken);

            if (duplicate)
                return Result.Failure(QuestionErrors.DuplicateContent);
        }

        question.IsActive = !question.IsActive;

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (QuestionConstraintErrors.IsDuplicateContent(ex))
        {
            return Result.Failure(QuestionErrors.DuplicateContent);
        }

        await hybridCache.RemoveAsync($"polls:{command.PollId}:available-questions", cancellationToken);
        return Result.Success();
    }
}
