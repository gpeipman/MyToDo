using MyToDo.Application.Auth;
using MyToDo.Application.Common;
using MyToDo.UnitTests.TestSupport;
using Moq;
using Xunit;

namespace MyToDo.UnitTests.Auth;

public sealed class LoginHandlerTests
{
    [Fact]
    public async Task Handle_UnknownEmail_StillVerifiesPassword_AndRejects()
    {
        // Arrange
        var db = TestDb.Create();
        var hasher = new FakePasswordHasher { VerifyResult = false };
        var tokens = new FakeTokenService();
        var handler = new LoginHandler(db.Object, hasher, tokens);

        // Act & Assert
        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new LoginCommand(TestData.Login(email: "nobody@example.com")), CancellationToken.None));

        Assert.Equal(401, error.StatusCode);
        Assert.Equal(1, hasher.VerifyCalls);
        Assert.Equal(0, tokens.IssueCalls);
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_WrongPassword_DoesNotUpdateUser_OrIssueToken()
    {
        // Arrange
        var user = TestData.User(email: "user@example.com");
        var db = TestDb.Create(users: [user]);
        var hasher = new FakePasswordHasher { VerifyResult = false };
        var tokens = new FakeTokenService();
        var handler = new LoginHandler(db.Object, hasher, tokens);

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new LoginCommand(TestData.Login(email: "  USER@Example.com ")), CancellationToken.None));

        Assert.Equal(1, hasher.VerifyCalls);
        Assert.Null(user.LastAuthenticatedUtc);
        Assert.Equal(0, tokens.IssueCalls);
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_ValidCredentials_UpdatesAuthenticationTime_AndIssuesToken()
    {
        // Arrange
        var user = TestData.User();
        var db = TestDb.Create(users: [user]);
        var hasher = new FakePasswordHasher { VerifyResult = true };
        var tokens = new FakeTokenService();
        var handler = new LoginHandler(db.Object, hasher, tokens);
        var before = DateTime.UtcNow;

        // Act
        var result = await handler.Handle(new LoginCommand(TestData.Login()), CancellationToken.None);

        // Assert
        Assert.Equal("Passw0rd!23", hasher.LastPassword);
        Assert.NotNull(user.LastAuthenticatedUtc);
        Assert.InRange(user.LastAuthenticatedUtc.Value, before, DateTime.UtcNow);
        Assert.Equal(user.LastAuthenticatedUtc, user.UpdatedAtUtc);
        Assert.Equal(0, hasher.HashCalls);
        Assert.Same(user, tokens.IssuedFor);
        Assert.Equal(user.Id.ToString(), result.Profile.Id);
        db.VerifySaved(Times.Once());
    }

    [Fact]
    public async Task Handle_LegacyHash_IsRehashedAfterSuccessfulLogin()
    {
        // Arrange
        var user = TestData.User(passwordHash: "legacy-hash", passwordSalt: "legacy-salt");
        var db = TestDb.Create(users: [user]);
        var hasher = new FakePasswordHasher { VerifyResult = true, NeedsRehashResult = true, HashToReturn = "new-hash", SaltToReturn = "new-salt" };
        var handler = new LoginHandler(db.Object, hasher, new FakeTokenService());

        // Act
        await handler.Handle(new LoginCommand(TestData.Login()), CancellationToken.None);

        // Assert
        Assert.Equal(1, hasher.HashCalls);
        Assert.Equal("new-hash", user.PasswordHash);
        Assert.Equal("new-salt", user.PasswordSalt);
        db.VerifySaved(Times.Once());
    }
}
