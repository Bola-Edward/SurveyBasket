
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.RateLimiting;
using SurveyBasket.API.Authentication.Filters;
using SurveyBasket.API.Features.Polls.Commands.CreatePoll;
using SurveyBasket.API.Features.Polls.Commands.DeletePoll;
using SurveyBasket.API.Features.Polls.Commands.TogglePollPublishStatus;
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
public class PollsController(ISender sender) : ControllerBase
{
    [HttpGet("")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsRead)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var polls = await sender.Send(new GetPollsQuery(), cancellationToken);
        return Ok(polls);
    }

    [HttpGet("current")]
    [MapToApiVersion(1.0)]
    [Authorize(Roles = DefaultRoles.MemberRoleName)]
    [HasPermission(DefaultPermissions.PollsReadCurrent)]
    public async Task<IActionResult> GetCurrentV1(CancellationToken cancellationToken)
    {
        var polls = await sender.Send(new GetCurrentPollsV1Query(), cancellationToken);
        return Ok(polls);
    }

    [HttpGet("current")]
    [MapToApiVersion(2.0)]
    [Authorize(Roles = DefaultRoles.MemberRoleName)]
    [HasPermission(DefaultPermissions.PollsReadCurrent)]
    public async Task<IActionResult> GetCurrentV2(CancellationToken cancellationToken)
    {
        var polls = await sender.Send(new GetCurrentPollsV2Query(), cancellationToken);
        return Ok(polls);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsRead)]
    public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken cancellationToken)
    {
        var query = new GetPollByIdQuery(id);
        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return Ok(result.Value);
    }

    [HttpPost]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsCreate)]
    public async Task<IActionResult> Add([FromBody] PollRequest request, CancellationToken cancellationToken)
    {
        var command = new CreatePollCommand(request.Title, request.Summary, request.StartsAt, request.EndsAt);
        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }


    [HttpPut("{id}")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsUpdate)]
    public async Task<IActionResult> Update([FromRoute] int id, [FromBody] PollRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdatePollCommand(id, request.Title, request.Summary, request.StartsAt, request.EndsAt);
        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsDelete)]
    public async Task<IActionResult> Delete(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeletePollCommand(id), cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }

    [HttpPut("{id}/toggle-publish")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsUpdate)]
    public async Task<IActionResult> TogglePublish([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new TogglePollPublishStatusCommand(id), cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }

}