namespace SurveyBasket.API.Contracts.Users.Requests;

public record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword
);

