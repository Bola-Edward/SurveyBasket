using Microsoft.Extensions.Caching.Hybrid;

namespace SurveyBasket.API.Features.Questions.Commands.UpdateQuestion;

public sealed class UpdateQuestionCommandHandler(ApplicationDbContext context, HybridCache hybridCache)
    : ICommandHandler<UpdateQuestionCommand, Result>
{
    public async Task<Result> Handle(UpdateQuestionCommand command, CancellationToken cancellationToken = default)
    {
        // Load inactive answers too, but keep soft-deleted polls out of scope.
        var question = await context.Questions
            .IgnoreQueryFilters()
            .Include(q => q.Answers)
            .SingleOrDefaultAsync(q => q.PollId == command.PollId &&
                q.Id == command.QuestionId && !q.Poll.IsDeleted, cancellationToken);

        if (question is null)
            return Result.Failure(QuestionErrors.NotFound);

        var duplicate = await context.Questions.AnyAsync(q =>
            q.PollId == command.PollId && q.Id != command.QuestionId &&
            q.Content == command.Content, cancellationToken);

        if (duplicate)
            return Result.Failure(QuestionErrors.DuplicateContent);

        question.Content = command.Content;
        UpdateAnswers(question, command.Answers);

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

    private static void UpdateAnswers(Question question, IReadOnlyList<string> answers)
    {
        var remaining = answers.ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Reuse existing IDs referenced by votes. Prefer the active row if historical copies exist.
        foreach (var answer in question.Answers.OrderByDescending(a => a.IsActive).ThenBy(a => a.Id))
            answer.IsActive = remaining.Remove(answer.Content);

        foreach (var content in remaining)
            question.Answers.Add(new Answer { Content = content });
    }
}
