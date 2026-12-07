using SurveyBasket.API.Authentication.Filters;

namespace SurveyBasket.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class RolesController(IRoleService roleService) : ControllerBase
{
    private readonly IRoleService _roleService = roleService;

    [HttpGet("")]
    [HasPermission(DefaultPermissions.RolesRead)]
    public async Task<IActionResult> GetAll([FromQuery] bool includeDisabled, CancellationToken cancellationToken)
    {
        var roles = await _roleService.GetAllAsync(includeDisabled, cancellationToken);
        return Ok(roles);
    }

    [HttpGet("{id}")]
    [HasPermission(DefaultPermissions.RolesRead)]
    public async Task<IActionResult> GetDetails([FromRoute] string id)
    {
        var result = await _roleService.GetDetailsAsync(id);

        if (result.IsFailure)
            return result.ToProblem();

        return Ok(result.Value);
    }


    [HttpPost("")]
    [HasPermission(DefaultPermissions.RolesCreate)]
    public async Task<IActionResult> Add([FromBody] RoleRequest request)
    {
        var result = await _roleService.AddAsync(request);

        if (result.IsFailure)
            return result.ToProblem();

        return CreatedAtAction(nameof(GetDetails), new { id = result.Value.Id }, result.Value);
    }


    [HttpPut("{id}")]
    [HasPermission(DefaultPermissions.RolesUpdate)]
    public async Task<IActionResult> Update([FromRoute] string id, [FromBody] RoleRequest request, CancellationToken cancellationToken)
    {
        var result = await _roleService.UpdateAsync(id, request, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }


    [HttpPut("{id}/toggle-status")]
    [HasPermission(DefaultPermissions.RolesUpdate)]
    public async Task<IActionResult> ToogleStatus([FromRoute] string id)
    {
        var result = await _roleService.ToggleStatusAsync(id);

        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }
}