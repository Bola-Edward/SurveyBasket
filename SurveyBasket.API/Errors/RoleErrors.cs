namespace SurveyBasket.API.Errors;

public class RoleErrors
{
    public static readonly Error NotFound =
        new("Roles.NotFound", "Role was not found", StatusCodes.Status404NotFound);

    public static readonly Error DuplicatedName =
        new("Roles.DuplicatedRole", "Another Role with the same Name already exists", StatusCodes.Status409Conflict);

    public static readonly Error InvalidPermissions =
        new("Roles.InvalidPermissions", "One or more permissions are invalid", StatusCodes.Status400BadRequest);

    public static readonly Error CreateFailed =
        new("Roles.CreateFailed", "Failed to create the role", StatusCodes.Status500InternalServerError);

    public static readonly Error AddClaimsFailed =
        new("Roles.AddClaimsFailed", "Failed to assign permissions to the role", StatusCodes.Status500InternalServerError);

    public static readonly Error UpdateFailed =
        new("Roles.UpdateFailed", "Failed to update the role", StatusCodes.Status500InternalServerError);

    public static readonly Error UpdateClaimsFailed =
        new("Roles.UpdateClaimsFailed", "Failed to update role permissions", StatusCodes.Status500InternalServerError);

    public static readonly Error DefaultRoleCannotBeUpdated =
        new("Roles.DefaultRoleCannotBeUpdated", "Default roles cannot be updated", StatusCodes.Status400BadRequest);
}
