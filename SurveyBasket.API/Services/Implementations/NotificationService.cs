using SurveyBasket.API.Helpers;

namespace SurveyBasket.API.Services.Implementations;

public class NotificationService(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IConfiguration configuration, IEmailService emailService) : INotificationService
{
    private readonly ApplicationDbContext _context = context;
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly IConfiguration _configuration = configuration;
    private readonly IEmailService _emailService = emailService;

    public async Task SendNewPollsNotification(int? pollId = null, CancellationToken cancellationToken = default)
    {
        var pollsQuery = _context.polls.AsNoTracking().Where(x => x.IsPublished);

        if (pollId.HasValue)
        {
            pollsQuery = pollsQuery.Where(x => x.Id == pollId.Value);
        }
        else
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            pollsQuery = pollsQuery.Where(x => x.StartsAt == today);
        }

        var polls = await pollsQuery.ToListAsync(cancellationToken);

        if (polls.Count == 0)
            return;

        var users = await _userManager.GetUsersInRoleAsync(DefaultRoles.MemberRoleName);

        foreach (var poll in polls)
        {
            foreach (var user in users)
            {
                await SendPollNotificationEmail(user, poll);
            }
        }
    }


    private async Task SendPollNotificationEmail(ApplicationUser user, Poll poll)
    {
        var origin = _configuration["FrontendUrl"];

        var emailBody = EmailBodyBuilder.GenerateEmailBody("PollNotification",
            templateModel: new Dictionary<string, string>
            {
                { "{{name}}", user.FirstName },
                { "{{pollTill}}", poll.Title },
                { "{{endDate}}", poll.EndsAt.ToString() },
                { "{{url}}", $"{origin}/polls/start/{poll.Id}" }
            }
        );

        await _emailService.SendAsync(user.Email!, $"📣 Survey Basket: New Poll - {poll.Title}", emailBody);
    }
}
