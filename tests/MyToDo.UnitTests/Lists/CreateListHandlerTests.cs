using MyToDo.Application.Common;
using MyToDo.Application.Lists;
using MyToDo.UnitTests.TestSupport;
using Moq;
using Xunit;

namespace MyToDo.UnitTests.Lists;

public sealed class CreateListHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();

    [Fact]
    public async Task Handle_Unauthenticated_ThrowsUnauthorized()
    {
        // Arrange
        var handler = new CreateListHandler(TestDb.Create().Object, new FakeCurrentUser(OwnerId, false));

        // Act & Assert
        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new CreateListCommand(TestData.CreateList()), CancellationToken.None));
        Assert.Equal(401, error.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_BlankName_ThrowsBadRequest_AndDoesNotSave(string name)
    {
        // Arrange
        var db = TestDb.Create();
        var handler = new CreateListHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new CreateListCommand(TestData.CreateList(name)), CancellationToken.None));
        Assert.Empty(db.Object.TaskLists);
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_TrimsName_AndSetsOwner()
    {
        // Arrange
        var db = TestDb.Create();
        var handler = new CreateListHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act
        var payload = await handler.Handle(
            new CreateListCommand(TestData.CreateList("  Groceries  ")), CancellationToken.None);

        // Assert
        var list = Assert.Single(db.Object.TaskLists);
        Assert.Equal(OwnerId, list.OwnerId);
        Assert.Equal("Groceries", list.Name);
        Assert.False(list.IsDefault);
        Assert.Equal(list.Id.ToString(), payload.Id);
        Assert.Equal("Groceries", payload.Name);
        db.VerifySaved(Times.Once());
    }

    [Fact]
    public async Task Handle_MakeDefault_DemotesOnlySameOwnersDefaults()
    {
        // Arrange
        var ownDefault = TestData.List(OwnerId, isDefault: true);
        var otherDefault = TestData.List(Guid.NewGuid(), isDefault: true);
        var db = TestDb.Create(lists: [ownDefault, otherDefault]);
        var handler = new CreateListHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act
        var created = await handler.Handle(
            new CreateListCommand(TestData.CreateList("New default", isDefault: true)), CancellationToken.None);

        // Assert
        Assert.True(created.IsDefault);
        Assert.False(ownDefault.IsDefault);
        Assert.True(otherDefault.IsDefault);
        db.VerifySaved(Times.Once());
    }
}
