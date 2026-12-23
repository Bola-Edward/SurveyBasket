using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using NSubstitute;
using SurveyBasket.API.Abstractions;
using SurveyBasket.API.Contracts.Authentication.Requests;
using SurveyBasket.API.Entities;
using SurveyBasket.API.Errors;
using SurveyBasket.API.Services.Implementations;

namespace SurveyBasket.UnitTests.Services;

public class AuthServiceResetPasswordTests
{
    private const string DecodedCode = "token";
    private readonly ResetPasswordRequest _request = new("user@example.com", "dG9rZW4", "Abcdef2!");
    private readonly UserManager<ApplicationUser> _users;
    private readonly AuthService _service;

    public AuthServiceResetPasswordTests()
    {
        _users = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(),
            null, null, null, null, null, null, null, null);
        _service = new AuthService(
            _users,
            signInManager: null!,
            jwtProvider: null!,
            claimsPrincipalFactory: null!,
            configuration: null!,
            emailService: null!,
            emailConfirmationService: null!);
    }

    [Fact]
    public async Task ResetPasswordAsync_WhenUserIsMissing_ReturnsInvalidCodeWithoutResetting()
    {
        _users.FindByEmailAsync(_request.Email).Returns(Task.FromResult<ApplicationUser?>(null));

        var result = await _service.ResetPasswordAsync(_request);

        Assert.Equal(UserErrors.InvalidCode, result.Error);
        await _users.DidNotReceive().ResetPasswordAsync(
            Arg.Any<ApplicationUser>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task ResetPasswordAsync_WhenEmailIsUnconfirmed_ReturnsInvalidCodeWithoutResetting()
    {
        var user = new ApplicationUser { Email = _request.Email, EmailConfirmed = false };
        _users.FindByEmailAsync(_request.Email).Returns(user);

        var result = await _service.ResetPasswordAsync(_request);

        Assert.Equal(UserErrors.InvalidCode, result.Error);
        await _users.DidNotReceive().ResetPasswordAsync(
            Arg.Any<ApplicationUser>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task ResetPasswordAsync_WhenCodeIsMalformed_ReturnsInvalidTokenWithoutResetting()
    {
        var request = _request with { Code = "A" }; // Invalid Base64Url length
        var user = new ApplicationUser { Email = request.Email, EmailConfirmed = true };
        _users.FindByEmailAsync(request.Email).Returns(user);
        _users.ErrorDescriber = new IdentityErrorDescriber();

        var result = await _service.ResetPasswordAsync(request);

        Assert.Equal("InvalidToken", result.Error.Code);
        Assert.Equal(StatusCodes.Status401Unauthorized, result.Error.StatusCode);
        await _users.DidNotReceive().ResetPasswordAsync(
            Arg.Any<ApplicationUser>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task ResetPasswordAsync_WhenIdentityRejectsReset_ReturnsIdentityErrorWithUnauthorizedStatus()
    {
        var user = new ApplicationUser { Email = _request.Email, EmailConfirmed = true };
        var error = new IdentityError { Code = "InvalidToken", Description = "Invalid reset token." };
        _users.FindByEmailAsync(_request.Email).Returns(user);
        _users.ResetPasswordAsync(user, DecodedCode, _request.NewPassword)
            .Returns(IdentityResult.Failed(error));

        var result = await _service.ResetPasswordAsync(_request);

        Assert.Equal(new Error(error.Code, error.Description, StatusCodes.Status401Unauthorized), result.Error);
    }

    [Fact]
    public async Task ResetPasswordAsync_WhenIdentityAcceptsDecodedCode_ResetsPasswordOnceAndSucceeds()
    {
        var user = new ApplicationUser { Email = _request.Email, EmailConfirmed = true };
        _users.FindByEmailAsync(_request.Email).Returns(user);
        _users.ResetPasswordAsync(user, DecodedCode, _request.NewPassword).Returns(IdentityResult.Success);

        var result = await _service.ResetPasswordAsync(_request);

        Assert.True(result.IsSuccess);
        await _users.Received(1).ResetPasswordAsync(user, DecodedCode, _request.NewPassword);
    }
}
