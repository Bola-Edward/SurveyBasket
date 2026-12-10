namespace SurveyBasket.API.Contracts.Users.Requests;

public record UpdateUserRequest(
    string FirstName,
    string LastName,
    string Email,
    IEnumerable<string>? Roles,
    bool IsDisabled
);
