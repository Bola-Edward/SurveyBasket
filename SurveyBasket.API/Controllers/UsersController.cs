
using SurveyBasket.API.Authentication.Filters;

namespace SurveyBasket.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UsersController(IUserService userService) : ControllerBase
{
    private readonly IUserService _userService = userService;

    [HttpGet("")]
    [HasPermission(DefaultPermissions.UsersRead)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await _userService.GetAllAsync(cancellationToken));
    }


    [HttpGet("{id}")]
    [HasPermission(DefaultPermissions.UsersRead)]
    public async Task<IActionResult> GetDetails([FromRoute] string id)
    {
        var result = await _userService.GetDetailsAsync(id);

        if (result.IsFailure)
            return result.ToProblem();

        return Ok(result.Value);
    }

    [HttpPost("")]
    [HasPermission(DefaultPermissions.UsersCreate)]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        var result = await _userService.CreateAsync(request, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return CreatedAtAction(nameof(GetDetails), new { id = result.Value.Id }, result.Value);
    }

    [HttpPut("{id}")]
    [HasPermission(DefaultPermissions.UsersUpdate)]
    public async Task<IActionResult> Update([FromRoute] string id, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        var result = await _userService.UpdateAsync(id, request, cancellationToken);

        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }

    [HttpPut("{id}/toggle-status")]
    [HasPermission(DefaultPermissions.UsersUpdate)]
    public async Task<IActionResult> ToggleStatus(string id)
    {
        var result = await _userService.ToggleStatus(id);

        if (result.IsFailure)
            return result.ToProblem();

        return NoContent();
    }

}