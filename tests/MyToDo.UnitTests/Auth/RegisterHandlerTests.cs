using MyToDo.Application.Auth;
using MyToDo.Application.Common;
using MyToDo.Domain.Entities;
using MyToDo.UnitTests.TestSupport;
using Moq;
using Xunit;

namespace MyToDo.UnitTests.Auth;

public sealed class RegisterHandlerTests
{
    [Fact]
    public async Task Handle_NormalizesEmail_AndCreatesDefaultList()
    {
        // Arrange
        var db = TestDb.Create();
        var hasher = new FakePasswordHasher { HashToReturn = "hash", SaltToReturn = "salt" };
        var tokens = new FakeTokenService();
        var handler = new RegisterHandler(db.Object, hasher, tokens);
        var request = TestData.Register(email: "  Alice@Example.COM  ", displayName: "  Alice  ");

        // Act
        var result = await handler.Handle(new RegisterCommand(request), CancellationToken.None);

        // Assert
        var user = Assert.Single(db.Object.Users);
        Assert.Equal("alice@example.com", user.Email);
        Assert.Equal("Alice", user.DisplayName);
        Assert.Equal("hash", user.PasswordHash);
        Assert.Equal("salt", user.PasswordSalt);
        Assert.Equal(request.Password, hasher.LastHashedPassword);

        var list = Assert.Single(db.Object.TaskLists);
        Assert.Equal(user.Id, list.OwnerId);
        Assert.Equal("Tasks", list.Name);
        Assert.True(list.IsDefault);

        Assert.Equal(user.Id.ToString(), result.Profile.Id);
        Assert.Equal("alice@example.com", result.Profile.Email);
        Assert.Same(user, tokens.IssuedFor);
        db.VerifySaved(Times.Once());
    }

    [Fact]
    public async Task Handle_UsesEmailPrefix_WhenDisplayNameIsBlank()
    {
        // Arrange
        var db = TestDb.Create();
        var handler = new RegisterHandler(db.Object, new FakePasswordHasher(), new FakeTokenService());
        var request = TestData.Register(email: "bob@example.com", displayName: "   ");

        // Act
        var result = await handler.Handle(new RegisterCommand(request), CancellationToken.None);

        // Assert
        Assert.Equal("bob", Assert.Single(db.Object.Users).DisplayName);
        Assert.Equal("bob", result.Profile.DisplayName);
    }

    [Fact]
    public async Task Handle_DuplicateEmail_ThrowsBadRequest_AndDoesNotSave()
    {
        // Arrange
        var existing = TestData.User(email: "taken@example.com");
        var db = TestDb.Create(users: [existing]);
        var handler = new RegisterHandler(db.Object, new FakePasswordHasher(), new FakeTokenService());

        // Act & Assert
        var error = await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new RegisterCommand(TestData.Register(email: " TAKEN@example.com ")), CancellationToken.None));

        Assert.Equal(400, error.StatusCode);
        Assert.Contains("already exists", error.Message);
        db.VerifySaved(Times.Never());
    }
}
