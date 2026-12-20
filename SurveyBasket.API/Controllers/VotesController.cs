using MediatR;
using Microsoft.AspNetCore.RateLimiting;
using SurveyBasket.API.Contracts.Votes.Requests;
using SurveyBasket.API.Features.Questions.Queries.GetAvailableQuestions;
using SurveyBasket.API.Features.Votes.Commands.SubmitVote;

namespace SurveyBasket.API.Controllers;

[Route("api/polls/{pollId}/[controller]")]
[ApiController]
[Authorize(Roles = DefaultRoles.MemberRoleName)]
[EnableRateLimiting("userLimit")]
public class VotesController(ISender sender) : ControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> Start([FromRoute] int pollId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetAvailableQuestionsQuery(pollId), cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return Ok(result.Value);
    }

    [HttpPost("")]
    public async Task<IActionResult> Vote([FromRoute] int pollId, [FromBody] VoteRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var answers = request.VoteAnswers.Select(a => new VoteSelection(a.QuestionId, a.AnswerId)).ToArray();
        var command = new SubmitVoteCommand(pollId, userId, answers);
        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return Created();
    }
}
