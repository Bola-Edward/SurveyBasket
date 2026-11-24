using SurveyBasket.API.Helpers;

namespace SurveyBasket.API.Services.Implementations;

public class NotificationService(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IConfiguration configuration, IEmailService emailService) : INotificationService
{
    private readonly ApplicationDbContext _context = context;
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly IConfiguration _configuration = configuration;
    private readonly IEmailService _emailService = emailService;

    public async Task SendNewPollsNotification(int? pollId = null)
    {
        IEnumerable<Poll> polls = [];

        if (pollId.HasValue)
        {
            var poll = await _context.polls.SingleOrDefaultAsync(x => x.Id == pollId && x.IsPublished);
            polls = [poll!];
        }
        else
        {
            polls = await _context.polls
                .Where(x => x.IsPublished && x.StartsAt == DateOnly.FromDateTime(DateTime.UtcNow))
                .AsNoTracking()
                .ToListAsync();
        }

        if (!polls.Any())
            return;

        //todo: Select Members Only
        var users = await _userManager.Users.ToListAsync();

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
