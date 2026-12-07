namespace SurveyBasket.API.Contracts.Roles.Requests;

public record RoleRequest(
    string Name,
    IEnumerable<string> Permissions
);
