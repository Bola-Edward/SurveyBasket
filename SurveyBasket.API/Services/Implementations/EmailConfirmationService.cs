using Microsoft.AspNetCore.WebUtilities;
using SurveyBasket.API.Helpers;

namespace SurveyBasket.API.Services.Implementations;

public class EmailConfirmationService(UserManager<ApplicationUser> userManager, IEmailService emailService, IConfiguration configuration) : IEmailConfirmationService
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly IEmailService _emailService = emailService;
    private readonly IConfiguration _configuration = configuration;

    public async Task SendConfirmationAsync(ApplicationUser user, CancellationToken cancellationToken = default)
    {
        // 1. Generate confirmation token
        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

        // 2. Encode token to make it URL-safe
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

        // 3. Queue email sending in Hangfire
        BackgroundJob.Enqueue<IEmailConfirmationService>(service => service.SendConfirmationEmailAsync(user.Id, code));
    }

    public async Task SendConfirmationEmailAsync(string userId, string code)
    {
        // 1. Retrieve user
        var user = await _userManager.FindByIdAsync(userId);

        if (user is null)
            return;

        // 2. Prepare confirmation URL
        var confirmationUrl = EmailBodyBuilder.FrontendLink(_configuration["FrontendUrl"], "/auth/emailConfirmation",
            new() { ["userId"] = user.Id, ["code"] = code });

        // 3. Generate email body
        var emailBody = EmailBodyBuilder.GenerateEmailBody(
            "EmailConfirmation",
            confirmationUrl,
            new Dictionary<string, string>
            {
                ["{{name}}"] = user.FirstName,
                ["{{userId}}"] = user.Id,
                ["{{code}}"] = code
            });

        // 4. Send email
        await _emailService.SendAsync(user.Email!, "Survey Basket: Email Confirmation", emailBody);
    }
}
