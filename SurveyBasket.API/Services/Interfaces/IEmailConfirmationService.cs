namespace SurveyBasket.API.Services.Interfaces;

public interface IEmailConfirmationService
{
    Task SendConfirmationAsync(ApplicationUser user, CancellationToken cancellationToken = default);
    Task SendConfirmationEmailAsync(string userId, string code);
}
