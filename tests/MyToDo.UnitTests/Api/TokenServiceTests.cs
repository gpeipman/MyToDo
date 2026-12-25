using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using MyToDo.Api.Services;
using MyToDo.UnitTests.TestSupport;
using Xunit;

namespace MyToDo.UnitTests.Api;

public sealed class TokenServiceTests
{
    private const string Secret = "unit-test-signing-key-0123456789abcdef0123456789abcdef";

    private static JwtSettings Settings(int expiryMinutes = 720) =>
        new(Secret, "MyToDo", "MyToDoClients", expiryMinutes);

    private static JwtSecurityTokenHandler TokenHandler() => new() { MapInboundClaims = false };

    private static TokenValidationParameters ValidationParameters(string secret = Secret) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = "MyToDo",
        ValidateAudience = true,
        ValidAudience = "MyToDoClients",
        ValidateLifetime = true,
        RequireExpirationTime = true,
        ClockSkew = TimeSpan.Zero,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret))
    };

    [Fact]
    public void Issue_CreatesSignedTokenWithExpectedClaimsAndLifetime()
    {
        // Arrange
        var user = TestData.User(email: "alice@example.com", displayName: "Alice");
        var before = DateTime.UtcNow;
        var service = new TokenService(Settings(expiryMinutes: 60));

        // Act
        var issued = service.Issue(user);

        // Assert
        var handler = TokenHandler();
        var principal = handler.ValidateToken(issued.AccessToken, ValidationParameters(), out _);
        var token = handler.ReadJwtToken(issued.AccessToken);

        Assert.Equal("MyToDo", token.Issuer);
        Assert.Contains("MyToDoClients", token.Audiences);
        Assert.Equal(user.Id.ToString(), principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value);
        Assert.Equal("alice@example.com", principal.FindFirst(JwtRegisteredClaimNames.Email)?.Value);
        Assert.Equal("Alice", principal.FindFirst("displayName")?.Value);
        Assert.False(string.IsNullOrWhiteSpace(principal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value));
        Assert.Equal(issued.ExpiresAtUtc, token.ValidTo, TimeSpan.FromSeconds(1));
        Assert.InRange(token.ValidTo, before.AddMinutes(59), DateTime.UtcNow.AddMinutes(61));
        Assert.DoesNotContain(user.PasswordHash, issued.AccessToken);
    }

    [Fact]
    public void Issue_GeneratesUniqueJti()
    {
        var service = new TokenService(Settings());
        var user = TestData.User();

        var first = new JwtSecurityTokenHandler().ReadJwtToken(service.Issue(user).AccessToken);
        var second = new JwtSecurityTokenHandler().ReadJwtToken(service.Issue(user).AccessToken);

        Assert.NotEqual(
            first.Claims.First(c => c.Type == JwtRegisteredClaimNames.Jti).Value,
            second.Claims.First(c => c.Type == JwtRegisteredClaimNames.Jti).Value);
    }

    [Fact]
    public void Issue_TokenSignatureRejectsDifferentKey()
    {
        var service = new TokenService(Settings());
        var issued = service.Issue(TestData.User());

        Assert.ThrowsAny<SecurityTokenValidationException>(() =>
            TokenHandler().ValidateToken(issued.AccessToken, ValidationParameters("another-signing-key-0123456789abcdef0123456789abcdef"), out _));
    }
}
