using SurveyBasket.API.Authentication.Filters;
using SurveyBasket.API.Contracts.Common.Requests;

namespace SurveyBasket.API.Controllers;

[Route("api/polls/{pollId}/[controller]")]
[ApiController]
public class QuestionsController(IQuestionService questionService) : ControllerBase
{
    private readonly IQuestionService _questionService = questionService;

    [HttpGet("")]
    [Authorize(Roles = $"{DefaultRoles.AdminRoleName},{DefaultRoles.MemberRoleName}")]
    [HasPermission(DefaultPermissions.QuestionsRead)]
    public async Task<IActionResult> GetAll([FromRoute] int pollId, [FromQuery] RequestFilters filters, CancellationToken cancellationToken)
    {
        var result = await _questionService.GetAllAsync(pollId, filters, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return Ok(result.Value);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = $"{DefaultRoles.AdminRoleName},{DefaultRoles.MemberRoleName}")]
    [HasPermission(DefaultPermissions.QuestionsRead)]
    public async Task<IActionResult> GetById([FromRoute] int pollId, [FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _questionService.GetByIdAsync(pollId, id, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return Ok(result.Value);
    }

    [HttpPost("")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.QuestionsCreate)]
    public async Task<IActionResult> Add([FromRoute] int pollId, [FromBody] QuestionRequest request, CancellationToken cancellationToken)
    {
        var result = await _questionService.AddAsync(pollId, request, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return CreatedAtAction(nameof(GetById), new { pollId, id = result.Value.Id }, result.Value);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.QuestionsUpdate)]
    public async Task<IActionResult> Update([FromRoute] int pollId, [FromRoute] int id, QuestionRequest request, CancellationToken cancellationToken)
    {
        var result = await _questionService.UpdateAsync(pollId, id, request, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }

    [HttpPut("{id}/toggle-status")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.QuestionsUpdate)]
    public async Task<IActionResult> TogglePublish([FromRoute] int pollId, [FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _questionService.ToggleStatusAsync(pollId, id, cancellationToken);
        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }
}
