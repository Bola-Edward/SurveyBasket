using SurveyBasket.API.Entities;

namespace SurveyBasket.UnitTests.Entities;

public class RefreshTokenTests
{
    [Fact]
    public void IsActive_WhenTokenIsUnexpiredAndNotRevoked_ReturnsTrue()
    {
        var token = new RefreshToken { ExpiresOn = DateTime.UtcNow.AddDays(1) };

        Assert.False(token.IsExpired);
        Assert.True(token.IsActive);
    }

    [Fact]
    public void IsActive_WhenTokenIsExpired_ReturnsFalse()
    {
        var token = new RefreshToken { ExpiresOn = DateTime.UtcNow.AddDays(-1) };

        Assert.True(token.IsExpired);
        Assert.False(token.IsActive);
    }

    [Fact]
    public void IsActive_WhenTokenIsRevokedBeforeExpiration_ReturnsFalse()
    {
        var now = DateTime.UtcNow;
        var token = new RefreshToken { ExpiresOn = now.AddDays(1), RevokedOn = now };

        Assert.False(token.IsExpired);
        Assert.False(token.IsActive);
    }
}
