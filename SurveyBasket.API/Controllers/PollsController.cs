
using Asp.Versioning;
using Microsoft.AspNetCore.RateLimiting;
using SurveyBasket.API.Authentication.Filters;
using SurveyBasket.API.Features.Polls.Commands.CreatePoll;
using SurveyBasket.API.Features.Polls.Commands.DeletePoll;
using SurveyBasket.API.Features.Polls.Commands.TogglePublish;
using SurveyBasket.API.Features.Polls.Commands.UpdatePoll;
using SurveyBasket.API.Features.Polls.Queries.GetCurrentPolls;
using SurveyBasket.API.Features.Polls.Queries.GetPollById;
using SurveyBasket.API.Features.Polls.Queries.GetPolls;

namespace SurveyBasket.API.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion(1.0)]
[ApiVersion(2.0)]
[EnableRateLimiting("userLimit")]
public class PollsController : ControllerBase
{
    [HttpGet("")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsRead)]
    public async Task<IActionResult> GetAll([FromServices] IQueryHandler<GetPollsQuery, IEnumerable<PollResponse>> handler, CancellationToken cancellationToken)
    {
        var polls = await handler.Handle(new GetPollsQuery(), cancellationToken);
        return Ok(polls);
    }

    [HttpGet("current")]
    [MapToApiVersion(1.0)]
    [Authorize(Roles = DefaultRoles.MemberRoleName)]
    [HasPermission(DefaultPermissions.PollsReadCurrent)]
    public async Task<IActionResult> GetCurrentV1([FromServices] IQueryHandler<GetCurrentPollsV1Query, IEnumerable<PollResponse>> handler, CancellationToken cancellationToken)
    {
        var polls = await handler.Handle(new GetCurrentPollsV1Query(), cancellationToken);
        return Ok(polls);
    }

    [HttpGet("current")]
    [MapToApiVersion(2.0)]
    [Authorize(Roles = DefaultRoles.MemberRoleName)]
    [HasPermission(DefaultPermissions.PollsReadCurrent)]
    public async Task<IActionResult> GetCurrentV2([FromServices] IQueryHandler<GetCurrentPollsV2Query, IEnumerable<PollResponseV2>> handler, CancellationToken cancellationToken)
    {
        var polls = await handler.Handle(new GetCurrentPollsV2Query(), cancellationToken);
        return Ok(polls);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsRead)]
    public async Task<IActionResult> GetById([FromRoute] int id, [FromServices] IQueryHandler<GetPollByIdQuery, Result<PollResponse>> handler, CancellationToken cancellationToken)
    {
        var query = new GetPollByIdQuery(id);
        var result = await handler.Handle(query, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return Ok(result.Value);
    }

    [HttpPost]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsCreate)]
    public async Task<IActionResult> Add([FromBody] PollRequest request, [FromServices] ICommandHandler<CreatePollCommand, Result<PollResponse>> handler, CancellationToken cancellationToken)
    {
        var command = new CreatePollCommand(request.Title, request.Summary, request.StartsAt, request.EndsAt);
        var result = await handler.Handle(command, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }


    [HttpPut("{id}")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsUpdate)]
    public async Task<IActionResult> Update([FromRoute] int id, [FromBody] PollRequest request, [FromServices] ICommandHandler<UpdatePollCommand, Result> handler, CancellationToken cancellationToken)
    {
        var command = new UpdatePollCommand(id, request.Title, request.Summary, request.StartsAt, request.EndsAt);
        var result = await handler.Handle(command, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsDelete)]
    public async Task<IActionResult> Delete(
        [FromRoute] int id,
        [FromServices] ICommandHandler<DeletePollCommand, Result> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new DeletePollCommand(id), cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }

    [HttpPut("{id}/toggle-publish")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsUpdate)]
    public async Task<IActionResult> TogglePublish([FromRoute] int id, [FromServices] ICommandHandler<TogglePublishCommand, Result> handler, CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new TogglePublishCommand(id), cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }

}