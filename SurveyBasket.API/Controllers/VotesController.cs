
using Microsoft.AspNetCore.RateLimiting;
using SurveyBasket.API.Contracts.Question.Responses;
using SurveyBasket.API.Contracts.Vote.Requests;
using SurveyBasket.API.Features.Questions.Queries.GetAvailableQuestions;

namespace SurveyBasket.API.Controllers;

[Route("api/polls/{pollId}/[controller]")]
[ApiController]
[Authorize(Roles = DefaultRoles.MemberRoleName)]
[EnableRateLimiting("userLimit")]
public class VotesController(IVoteService voteService) : ControllerBase
{
    private readonly IVoteService _voteService = voteService;

    [HttpGet("")]
    public async Task<IActionResult> Start([FromRoute] int pollId, [FromServices] IQueryHandler<GetAvailableQuestionsQuery, Result<IEnumerable<QuestionResponse>>> handler, CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new GetAvailableQuestionsQuery(pollId), cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return Ok(result.Value);
    }

    [HttpPost("")]
    public async Task<IActionResult> Vote([FromRoute] int pollId, [FromBody] VoteRequest request, CancellationToken cancellationToken)
    {
        var result = await _voteService.AddAsync(pollId, User.GetUserId()!, request, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return Created();
    }
}
