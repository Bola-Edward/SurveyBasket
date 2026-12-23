using Microsoft.AspNetCore.Identity;
using NSubstitute;
using SurveyBasket.API.Contracts.Authentication.Requests;
using SurveyBasket.API.Entities;
using SurveyBasket.API.Errors;
using SurveyBasket.API.Services.Implementations;
using SurveyBasket.API.Services.Interfaces;

namespace SurveyBasket.UnitTests.Services;

public class AuthServiceTests
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly IEmailConfirmationService _confirmation = Substitute.For<IEmailConfirmationService>();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _users = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(),
            null, null, null, null, null, null, null, null);

        // Resending only uses UserManager and the confirmation service.
        _service = new AuthService(
            _users,
            signInManager: null!,
            jwtProvider: null!,
            claimsPrincipalFactory: null!,
            configuration: null!,
            emailService: null!,
            emailConfirmationService: _confirmation);
    }

    [Fact]
    public async Task ResendConfirmationEmailAsync_WhenUserIsMissing_ReturnsNotFoundWithoutSending()
    {
        // Arrange
        var request = new ResendConfirmationEmailRequest("missing@example.com");
        _users.FindByEmailAsync(request.Email)
            .Returns(Task.FromResult<ApplicationUser?>(null));

        // Act
        var result = await _service.ResendConfirmationEmailAsync(request);

        // Assert
        Assert.Equal(UserErrors.NotFound, result.Error);
        await _confirmation.DidNotReceive().SendConfirmationAsync(
            Arg.Any<ApplicationUser>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ResendConfirmationEmailAsync_WhenEmailIsConfirmed_ReturnsAlreadyConfirmedWithoutSending()
    {
        // Arrange
        var request = new ResendConfirmationEmailRequest("confirmed@example.com");
        var user = new ApplicationUser { Email = request.Email, EmailConfirmed = true };
        _users.FindByEmailAsync(request.Email).Returns(user);

        // Act
        var result = await _service.ResendConfirmationEmailAsync(request);

        // Assert
        Assert.Equal(UserErrors.EmailAlreadyConfirmed, result.Error);
        await _confirmation.DidNotReceive().SendConfirmationAsync(
            Arg.Any<ApplicationUser>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ResendConfirmationEmailAsync_WhenEmailIsUnconfirmed_RequestsConfirmationOnceAndSucceeds()
    {
        // Arrange
        var request = new ResendConfirmationEmailRequest("pending@example.com");
        var user = new ApplicationUser { Email = request.Email, EmailConfirmed = false };
        _users.FindByEmailAsync(request.Email).Returns(user);

        // Act
        var result = await _service.ResendConfirmationEmailAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        await _confirmation.Received(1).SendConfirmationAsync(user, Arg.Any<CancellationToken>());
    }
}
