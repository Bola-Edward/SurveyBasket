namespace SurveyBasket.API.Services.Interfaces;

public interface INotificationService
{
    Task SendNewPollsNotification(int? pollId = null, CancellationToken cancellation = default);
}
