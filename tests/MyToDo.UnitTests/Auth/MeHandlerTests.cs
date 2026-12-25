using MyToDo.Application.Auth;
using MyToDo.Application.Common;
using MyToDo.UnitTests.TestSupport;
using Xunit;

namespace MyToDo.UnitTests.Auth;

public sealed class MeHandlerTests
{
    [Fact]
    public async Task Handle_Unauthenticated_ThrowsUnauthorized()
    {
        // Arrange
        var handler = new MeHandler(TestDb.Create().Object, new FakeCurrentUser(Guid.NewGuid(), isAuthenticated: false));

        // Act & Assert
        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new MeQuery(), CancellationToken.None));
        Assert.Equal(401, error.StatusCode);
    }

    [Fact]
    public async Task Handle_UnknownUser_ThrowsNotFound()
    {
        // Arrange
        var handler = new MeHandler(TestDb.Create().Object, new FakeCurrentUser(Guid.NewGuid()));

        // Act & Assert
        var error = await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new MeQuery(), CancellationToken.None));
        Assert.Equal(404, error.StatusCode);
    }

    [Fact]
    public async Task Handle_ReturnsProfile_UsingCreatedAtFallback()
    {
        // Arrange
        var user = TestData.User();
        var handler = new MeHandler(TestDb.Create(users: [user]).Object, new FakeCurrentUser(user.Id));

        // Act
        var profile = await handler.Handle(new MeQuery(), CancellationToken.None);

        // Assert
        Assert.Equal(user.Id.ToString(), profile.Id);
        Assert.Equal(user.Email, profile.Email);
        Assert.Equal(user.DisplayName, profile.DisplayName);
        Assert.Equal(TestData.Now, profile.LastAuthenticatedUtc);
    }
}
