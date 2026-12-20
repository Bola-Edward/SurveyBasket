using Microsoft.Data.SqlClient;
using SurveyBasket.API.Features.Polls.Queries.GetCurrentPolls;

namespace SurveyBasket.API.Features.Votes.Commands.SubmitVote;

public sealed class SubmitVoteCommandHandler(ApplicationDbContext context)
    : ICommandHandler<SubmitVoteCommand, Result>
{
    public async Task<Result> Handle(SubmitVoteCommand command, CancellationToken cancellationToken = default)
    {
        var alreadyVoted = await context.Votes.AnyAsync(
            v => v.PollId == command.PollId && v.UserId == command.UserId, cancellationToken);

        if (alreadyVoted)
            return Result.Failure(VoteErrors.AlreadyVoted);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var available = await context.polls.CurrentOn(today)
            .AnyAsync(p => p.Id == command.PollId, cancellationToken);

        if (!available)
            return Result.Failure(PollErrors.NotFound);

        var questionIds = await context.Questions
            .Where(q => q.PollId == command.PollId)
            .Select(q => q.Id)
            .ToListAsync(cancellationToken);

        var submittedIds = command.Answers.Select(a => a.QuestionId).ToHashSet();
        if (submittedIds.Count == 0 || submittedIds.Count != command.Answers.Count ||
            !submittedIds.SetEquals(questionIds))
            return Result.Failure(VoteErrors.InvalidQuestions);

        var answerIds = command.Answers.Select(a => a.AnswerId).ToArray();
        var answers = await context.Answers
            .Where(a => a.Question.PollId == command.PollId && answerIds.Contains(a.Id))
            .Select(a => new { a.QuestionId, a.Id })
            .ToListAsync(cancellationToken);

        var validPairs = answers.Select(a => (a.QuestionId, a.Id)).ToHashSet();
        if (command.Answers.Any(a => !validPairs.Contains((a.QuestionId, a.AnswerId))))
            return Result.Failure(VoteErrors.InvalidAnswers);

        var vote = new Vote
        {
            PollId = command.PollId,
            UserId = command.UserId,
            VoteAnswers = command.Answers.Select(a => new VoteAnswer
            {
                QuestionId = a.QuestionId,
                AnswerId = a.AnswerId
            }).ToList()
        };

        context.Votes.Add(vote);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 } sql &&
            sql.Message.Contains("IX_Votes_PollId_UserId", StringComparison.Ordinal))
        {
            // Another request saved this user's vote after the initial check.
            return Result.Failure(VoteErrors.AlreadyVoted);
        }

        return Result.Success();
    }
}
