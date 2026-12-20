using Microsoft.Extensions.Caching.Hybrid;
using SurveyBasket.API.Contracts.Questions.Responses;

namespace SurveyBasket.API.Features.Questions.Commands.CreateQuestion;

public sealed class CreateQuestionCommandHandler(ApplicationDbContext context, HybridCache hybridCache)
    : ICommandHandler<CreateQuestionCommand, Result<QuestionResponse>>
{
    public async Task<Result<QuestionResponse>> Handle(CreateQuestionCommand command, CancellationToken cancellationToken = default)
    {
        var pollExists = await context.polls.AnyAsync(p => p.Id == command.PollId, cancellationToken);
        if (!pollExists)
            return Result<QuestionResponse>.Failure(QuestionErrors.PollNotFound);

        var duplicate = await context.Questions.AnyAsync(
            q => q.PollId == command.PollId && q.Content == command.Content, cancellationToken);
        if (duplicate)
            return Result<QuestionResponse>.Failure(QuestionErrors.DuplicateContent);

        var question = new Question
        {
            PollId = command.PollId,
            Content = command.Content,
            Answers = command.Answers.Select(content => new Answer { Content = content }).ToList()
        };

        context.Questions.Add(question);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (QuestionConstraintErrors.IsDuplicateContent(ex))
        {
            // Another request inserted the same question after the duplicate check.
            return Result<QuestionResponse>.Failure(QuestionErrors.DuplicateContent);
        }

        await hybridCache.RemoveAsync($"polls:{command.PollId}:available-questions", cancellationToken);

        return Result<QuestionResponse>.Success(question.Adapt<QuestionResponse>());
    }
}
