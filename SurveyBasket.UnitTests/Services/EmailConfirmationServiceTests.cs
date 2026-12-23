using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using SurveyBasket.API.Entities;
using SurveyBasket.API.Services.Implementations;
using SurveyBasket.API.Services.Interfaces;

namespace SurveyBasket.UnitTests.Services;

public class EmailConfirmationServiceTests : IDisposable
{
    private readonly IUserStore<ApplicationUser> _store = Substitute.For<IUserStore<ApplicationUser>>();
    private readonly IEmailService _emailService = Substitute.For<IEmailService>();
    private readonly ServiceProvider _provider;
    private readonly EmailConfirmationService _service;

    public EmailConfirmationServiceTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIdentityCore<ApplicationUser>();
        services.AddSingleton(_store);
        _provider = services.BuildServiceProvider();

        var configuration = new ConfigurationManager { ["FrontendUrl"] = "https://example.com/" };
        _service = new EmailConfirmationService(
            _provider.GetRequiredService<UserManager<ApplicationUser>>(), _emailService, configuration);
    }

    [Fact]
    public async Task SendConfirmationEmailAsync_WhenUserIsMissing_DoesNotSendEmail()
    {
        // Arrange
        _store.FindByIdAsync("missing", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<ApplicationUser?>(null));

        // Act
        await _service.SendConfirmationEmailAsync("missing", "test-code");

        // Assert
        await _emailService.DidNotReceive().SendAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendConfirmationEmailAsync_WhenUserExists_SendsOneConfirmationEmail()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-123", FirstName = "Bola", Email = "bola@example.com" };
        const string expectedUrl = "https://example.com/auth/emailConfirmation?userId=user-123&code=test-code";
        _store.FindByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        // Act
        await _service.SendConfirmationEmailAsync(user.Id, "test-code");

        // Assert
        await _emailService.Received(1).SendAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        await _emailService.Received().SendAsync(
            "bola@example.com", "Survey Basket: Email Confirmation",
            Arg.Is<string>(body => body.Contains("Bola") && body.Contains($"href=\"{System.Net.WebUtility.HtmlEncode(expectedUrl)}\"")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendConfirmationEmailAsync_WhenEmailServiceFails_PropagatesException()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-123", FirstName = "Bola", Email = "bola@example.com" };
        _store.FindByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var failure = new TimeoutException("Email delivery timed out.");
        _emailService.SendAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(failure));

        // Act & Assert
        var exception = await Assert.ThrowsAsync<TimeoutException>(
            () => _service.SendConfirmationEmailAsync(user.Id, "test-code"));

        Assert.Same(failure, exception);
    }

    public void Dispose() => _provider.Dispose();
}
