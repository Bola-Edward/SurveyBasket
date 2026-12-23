using Microsoft.AspNetCore.Identity;
using NSubstitute;
using SurveyBasket.API.Contracts.Authentication.Requests;
using SurveyBasket.API.Entities;
using SurveyBasket.API.Errors;
using SurveyBasket.API.Services.Implementations;

namespace SurveyBasket.UnitTests.Services;

public class AuthServiceConfirmEmailTests
{
    private const string EncodedCode = "dG9rZW4"; // Base64Url for "token"
    private const string DecodedCode = "token";
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AuthService _service;

    public AuthServiceConfirmEmailTests()
    {
        _userManager = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(),
            null, null, null, null, null, null, null, null);

        _service = new AuthService(
            _userManager,
            signInManager: null!,
            jwtProvider: null!,
            claimsPrincipalFactory: null!,
            configuration: null!,
            emailService: null!,
            emailConfirmationService: null!);
    }

    [Fact]
    public async Task ConfirmEmailAsync_WhenUserIsMissing_ReturnsNotFound()
    {
        // Arrange
        var request = new ConfirmEmailRequest("missing", EncodedCode);
        _userManager.FindByIdAsync(request.UserId).Returns(Task.FromResult<ApplicationUser?>(null));

        // Act
        var result = await _service.ConfirmEmailAsync(request);

        // Assert
        Assert.Equal(UserErrors.NotFound, result.Error);
        await _userManager.DidNotReceive().ConfirmEmailAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>());
    }

    [Fact]
    public async Task ConfirmEmailAsync_WhenEmailIsAlreadyConfirmed_SkipsConfirmation()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-1", EmailConfirmed = true };
        var request = new ConfirmEmailRequest(user.Id, EncodedCode);
        _userManager.FindByIdAsync(user.Id).Returns(user);

        // Act
        var result = await _service.ConfirmEmailAsync(request);

        // Assert
        Assert.Equal(UserErrors.EmailAlreadyConfirmed, result.Error);
        await _userManager.DidNotReceive().ConfirmEmailAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>());
    }

    [Fact]
    public async Task ConfirmEmailAsync_WhenCodeIsMalformed_ReturnsInvalidCodeWithoutCallingIdentityConfirmation()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-1", EmailConfirmed = false };
        var request = new ConfirmEmailRequest(user.Id, "A"); // Invalid Base64Url length
        _userManager.FindByIdAsync(user.Id).Returns(user);

        // Act
        var result = await _service.ConfirmEmailAsync(request);

        // Assert
        Assert.Equal(UserErrors.InvalidEmailConfirmationCode, result.Error);
        await _userManager.DidNotReceive().ConfirmEmailAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>());
    }

    [Fact]
    public async Task ConfirmEmailAsync_WhenIdentityRejectsDecodedCode_ReturnsInvalidCode()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-1", EmailConfirmed = false };
        var request = new ConfirmEmailRequest(user.Id, EncodedCode);
        _userManager.FindByIdAsync(user.Id).Returns(user);
        _userManager.ConfirmEmailAsync(user, DecodedCode)
            .Returns(IdentityResult.Failed(new IdentityError { Code = "InvalidToken" }));

        // Act
        var result = await _service.ConfirmEmailAsync(request);

        // Assert
        Assert.Equal(UserErrors.InvalidEmailConfirmationCode, result.Error);
        await _userManager.Received(1).ConfirmEmailAsync(user, DecodedCode);
    }

    [Fact]
    public async Task ConfirmEmailAsync_WhenIdentityAcceptsDecodedCode_ReturnsSuccess()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-1", EmailConfirmed = false };
        var request = new ConfirmEmailRequest(user.Id, EncodedCode);
        _userManager.FindByIdAsync(user.Id).Returns(user);
        _userManager.ConfirmEmailAsync(user, DecodedCode).Returns(IdentityResult.Success);

        // Act
        var result = await _service.ConfirmEmailAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        await _userManager.Received(1).ConfirmEmailAsync(user, DecodedCode);
    }
}
