
using Microsoft.AspNetCore.RateLimiting;
using SurveyBasket.API.Contracts.Question.Responses;
using SurveyBasket.API.Contracts.Vote.Requests;
using SurveyBasket.API.Features.Questions.Queries.GetAvailableQuestions;
using SurveyBasket.API.Features.Votes.Commands.SubmitVote;

namespace SurveyBasket.API.Controllers;

[Route("api/polls/{pollId}/[controller]")]
[ApiController]
[Authorize(Roles = DefaultRoles.MemberRoleName)]
[EnableRateLimiting("userLimit")]
public class VotesController : ControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> Start([FromRoute] int pollId, [FromServices] IQueryHandler<GetAvailableQuestionsQuery, Result<IEnumerable<QuestionResponse>>> handler, CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new GetAvailableQuestionsQuery(pollId), cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return Ok(result.Value);
    }

    [HttpPost("")]
    public async Task<IActionResult> Vote([FromRoute] int pollId, [FromBody] VoteRequest request, [FromServices] ICommandHandler<SubmitVoteCommand, Result> handler, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var answers = request.VoteAnswers.Select(a => new VoteSelection(a.QuestionId, a.AnswerId)).ToArray();
        var command = new SubmitVoteCommand(pollId, userId, answers);
        var result = await handler.Handle(command, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return Created();
    }
}
