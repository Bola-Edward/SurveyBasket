namespace SurveyBasket.API.Features.Votes.Commands.SubmitVote;

public sealed record SubmitVoteCommand(
    int PollId,
    string UserId,
    IReadOnlyList<VoteSelection> Answers
) : ICommand<Result>;
