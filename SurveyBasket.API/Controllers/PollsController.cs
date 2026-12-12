
using Microsoft.AspNetCore.RateLimiting;
using SurveyBasket.API.Authentication.Filters;

namespace SurveyBasket.API.Controllers;

[Route("api/[controller]")]
[ApiController]
[EnableRateLimiting("userLimit")]
public class PollsController(IPollService pollService) : ControllerBase
{
    private readonly IPollService _pollService = pollService;

    [HttpGet("")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsRead)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var polls = await _pollService.GetAllAsync(cancellationToken);
        return Ok(polls);
    }

    [HttpGet("current")]
    [Authorize(Roles = DefaultRoles.MemberRoleName)]
    [HasPermission(DefaultPermissions.PollsReadCurrent)]
    public async Task<IActionResult> GetCurrent(CancellationToken cancellationToken)
    {
        var polls = await _pollService.GetCurrentAsync(cancellationToken);
        return Ok(polls);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsRead)]
    public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _pollService.GetByIdAsync(id, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return Ok(result.Value);
    }

    [HttpPost]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsCreate)]
    public async Task<IActionResult> Add([FromBody] PollRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _pollService.AddAsync(request);

        if (result.IsFailure)
            return result.ToProblem();

        return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }


    [HttpPut("{id}")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsUpdate)]
    public async Task<IActionResult> Update([FromRoute] int id, [FromBody] PollRequest request, CancellationToken cancellationToken)
    {
        var result = await _pollService.UpdateAsync(id, request, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsDelete)]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _pollService.DeleteAsync(id, cancellationToken);
        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }

    [HttpPut("{id}/togglePublish")]
    [Authorize(Roles = DefaultRoles.AdminRoleName)]
    [HasPermission(DefaultPermissions.PollsUpdate)]
    public async Task<IActionResult> TogglePublish([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _pollService.TogglePublishStatusAsync(id, cancellationToken);
        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }

}