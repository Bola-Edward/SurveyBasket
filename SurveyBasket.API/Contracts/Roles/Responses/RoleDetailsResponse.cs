namespace SurveyBasket.API.Contracts.Roles.Responses;

public record RoleDetailsResponse(
    string Id,
    string Name,
    bool IsDeleted,
    IEnumerable<string> Permissions
);