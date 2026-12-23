using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using NSubstitute;
using SurveyBasket.API.Abstractions.Constants;
using SurveyBasket.API.Authentication;
using SurveyBasket.API.Entities;
using SurveyBasket.API.Errors;
using SurveyBasket.API.Services.Implementations;

namespace SurveyBasket.UnitTests.Services;

public class AuthServiceLoginTests
{
    private const string Email = "member@example.com";
    private const string Password = "test-password";
    private readonly ApplicationUser _user = new() { Id = "user-1", Email = Email, EmailConfirmed = true };
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly IUserClaimsPrincipalFactory<ApplicationUser> _claims =
        Substitute.For<IUserClaimsPrincipalFactory<ApplicationUser>>();
    private readonly IJwtProvider _jwt = Substitute.For<IJwtProvider>();
    private readonly AuthService _service;

    public AuthServiceLoginTests()
    {
        _users = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(),
            null, null, null, null, null, null, null, null);
        _signIn = Substitute.For<SignInManager<ApplicationUser>>(
            _users, new HttpContextAccessor(), _claims, null, null, null, null);
        _service = new AuthService(_users, _signIn, _jwt, _claims,
            configuration: null!, emailService: null!, emailConfirmationService: null!);
        _users.FindByEmailAsync(Email).Returns(_user);
    }

    [Fact]
    public async Task GetTokenAsync_WhenUserIsMissing_ReturnsInvalidCredentialsBeforePasswordCheck()
    {
        _users.FindByEmailAsync(Email).Returns(Task.FromResult<ApplicationUser?>(null));

        var result = await _service.GetTokenAsync(Email, Password, CancellationToken.None);

        Assert.Equal(UserErrors.InvalidCredentials, result.Error);
        await _signIn.DidNotReceiveWithAnyArgs().CheckPasswordSignInAsync(default!, default!, default);
        await AssertNoTokensIssuedAsync();
    }

    [Fact]
    public async Task GetTokenAsync_WhenUserIsDisabled_RejectsBeforePasswordCheck()
    {
        _user.IsDisabled = true;

        var result = await _service.GetTokenAsync(Email, Password, CancellationToken.None);

        Assert.Equal(UserErrors.DisabledUser, result.Error);
        await _signIn.DidNotReceiveWithAnyArgs().CheckPasswordSignInAsync(default!, default!, default);
        await AssertNoTokensIssuedAsync();
    }

    [Fact]
    public async Task GetTokenAsync_WhenSignInIsNotAllowed_ReturnsEmailNotConfirmed()
    {
        _user.EmailConfirmed = false;
        _signIn.CheckPasswordSignInAsync(_user, Password, true).Returns(SignInResult.NotAllowed);

        var result = await _service.GetTokenAsync(Email, Password, CancellationToken.None);

        Assert.Equal(AuthErrors.EmailNotConfirmed, result.Error);
        await AssertNoTokensIssuedAsync();
    }

    [Fact]
    public async Task GetTokenAsync_WhenSignInIsLockedOut_ReturnsLockedUser()
    {
        _signIn.CheckPasswordSignInAsync(_user, Password, true).Returns(SignInResult.LockedOut);

        var result = await _service.GetTokenAsync(Email, Password, CancellationToken.None);

        Assert.Equal(UserErrors.LockedUser, result.Error);
        await AssertNoTokensIssuedAsync();
    }

    [Fact]
    public async Task GetTokenAsync_WhenPasswordIsIncorrect_ReturnsInvalidCredentials()
    {
        _signIn.CheckPasswordSignInAsync(_user, Password, true).Returns(SignInResult.Failed);

        var result = await _service.GetTokenAsync(Email, Password, CancellationToken.None);

        Assert.Equal(AuthErrors.InvalidCredentials, result.Error);
        await AssertNoTokensIssuedAsync();
    }

    [Fact]
    public async Task GetTokenAsync_WhenLoginSucceeds_ReturnsTokensAndUpdatesUser()
    {
        _signIn.CheckPasswordSignInAsync(_user, Password, true).Returns(SignInResult.Success);
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Role, "Member"),
            new Claim(DefaultPermissions.Type, "Polls.Read")
        });
        _claims.CreateAsync(_user).Returns(new ClaimsPrincipal(identity));
        _jwt.GenerateToken(_user,
            Arg.Is<IEnumerable<string>>(roles => roles.SequenceEqual(new[] { "Member" })),
            Arg.Is<IEnumerable<string>>(permissions => permissions.SequenceEqual(new[] { "Polls.Read" })))
            .Returns(("test-jwt", 900));
        _users.UpdateAsync(_user).Returns(IdentityResult.Success);

        var before = DateTime.UtcNow;
        var result = await _service.GetTokenAsync(Email, Password, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var response = result.Value;
        Assert.Equal(("test-jwt", 900), (response.Token, response.ExpiresIn));
        var refresh = Assert.Single(_user.RefreshTokens);
        Assert.NotEmpty(refresh.Token);
        Assert.Equal(refresh.Token, response.RefreshToken);
        Assert.InRange(refresh.ExpiresOn, before.AddDays(14), DateTime.UtcNow.AddDays(14));
        Assert.Equal(refresh.ExpiresOn, response.RefreshTokenExpiration);
        await _users.Received(1).UpdateAsync(_user);
    }

    [Fact]
    public async Task GetTokenAsync_WhenRefreshTokenUpdateFails_ReturnsRefreshTokenUpdateFailed()
    {
        _signIn.CheckPasswordSignInAsync(_user, Password, true).Returns(SignInResult.Success);
        _claims.CreateAsync(_user).Returns(new ClaimsPrincipal(new ClaimsIdentity()));
        _jwt.GenerateToken(_user, Arg.Any<IEnumerable<string>>(), Arg.Any<IEnumerable<string>>())
            .Returns(("test-jwt", 900));
        _users.UpdateAsync(_user).Returns(IdentityResult.Failed(new IdentityError { Code = "ConcurrencyFailure" }));

        var result = await _service.GetTokenAsync(Email, Password, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthErrors.RefreshTokenUpdateFailed, result.Error);
        await _users.Received(1).UpdateAsync(_user);
    }

    private async Task AssertNoTokensIssuedAsync()
    {
        await _claims.DidNotReceive().CreateAsync(Arg.Any<ApplicationUser>());
        _jwt.DidNotReceiveWithAnyArgs().GenerateToken(default!, default!, default!);
        Assert.Empty(_user.RefreshTokens);
        await _users.DidNotReceive().UpdateAsync(Arg.Any<ApplicationUser>());
    }
}
