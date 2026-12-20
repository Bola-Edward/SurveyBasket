using MediatR;
using SurveyBasket.API.Authentication.Filters;
using SurveyBasket.API.Contracts.Common.Requests;
using SurveyBasket.API.Features.Questions.Commands.CreateQuestion;
using SurveyBasket.API.Features.Questions.Commands.ToggleQuestionStatus;
using SurveyBasket.API.Features.Questions.Commands.UpdateQuestion;
using SurveyBasket.API.Features.Questions.Queries.GetQuestionById;
using SurveyBasket.API.Features.Questions.Queries.GetQuestions;

namespace SurveyBasket.API.Controllers;

[Route("api/polls/{pollId}/[controller]")]
[ApiController]
public class QuestionsController(ISender sender) : ControllerBase
{
    [HttpGet("")]
    [Authorize(Roles = $"{DefaultRoles.AdminRoleName},{DefaultRoles.MemberRoleName}")]
    [HasPermission(DefaultPermissions.QuestionsRead)]
    public async Task<IActionResult> GetAll([FromRoute] int pollId, [FromQuery] RequestFilters filters, CancellationToken cancellationToken)
    {
        var query = new GetQuestionsQuery(pollId, filters);
        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return Ok(result.Value);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = $"{DefaultRoles.AdminRoleName},{DefaultRoles.MemberRoleName}")]
    [HasPermission(DefaultPermissions.QuestionsRead)]
    public async Task<IActionResult> GetById([FromRoute] int pollId, [FromRoute] int id, CancellationToken cancellationToken)
    {
        var query = new GetQuestionByIdQuery(pollId, id);
        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return Ok(result.Value);
    }

    [HttpPost("")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.QuestionsCreate)]
    public async Task<IActionResult> Add([FromRoute] int pollId, [FromBody] QuestionRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateQuestionCommand(pollId, request.Content, request.Answers);
        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return CreatedAtAction(nameof(GetById), new { pollId, id = result.Value.Id }, result.Value);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.QuestionsUpdate)]
    public async Task<IActionResult> Update(
        [FromRoute] int pollId,
        [FromRoute] int id,
        [FromBody] QuestionRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateQuestionCommand(pollId, id, request.Content, request.Answers);
        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }

    [HttpPut("{id}/toggle-status")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.QuestionsUpdate)]
    public async Task<IActionResult> ToggleStatus([FromRoute] int pollId, [FromRoute] int id, CancellationToken cancellationToken)
    {
        var command = new ToggleQuestionStatusCommand(pollId, id);
        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }
}
