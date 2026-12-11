using MailKit.Security;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MailKit.Net.Smtp;

namespace SurveyBasket.API.Health;

public class EmailHealthCheck : IHealthCheck
{
    private readonly EmailSettings _emailSettings;

    public EmailHealthCheck(IOptions<EmailSettings> options)
    {
        _emailSettings = options.Value;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var smtpClient = new SmtpClient();

        try
        {
            await smtpClient.ConnectAsync(_emailSettings.Host, _emailSettings.Port, SecureSocketOptions.StartTls, cancellationToken);

            await smtpClient.AuthenticateAsync(_emailSettings.Username, _emailSettings.Password, cancellationToken);

            return HealthCheckResult.Healthy("SMTP server is available and authentication succeeded.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("SMTP server is unavailable or authentication failed.", ex);
        }
    }
}
