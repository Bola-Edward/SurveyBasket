namespace SurveyBasket.API.Contracts.Users.Responses;

public record UserProfileResponse(
    string Email,
    string UserName,
    string FirstName,
    string LastName
);
