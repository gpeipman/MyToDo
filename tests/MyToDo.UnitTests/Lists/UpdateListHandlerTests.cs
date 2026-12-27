using MyToDo.Application.Common;
using MyToDo.Application.Lists;
using MyToDo.UnitTests.TestSupport;
using Moq;
using Xunit;

namespace MyToDo.UnitTests.Lists;

public sealed class UpdateListHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();

    [Fact]
    public async Task Handle_Unauthenticated_ThrowsUnauthorized()
    {
        var handler = new UpdateListHandler(TestDb.Create().Object, new FakeCurrentUser(OwnerId, false));

        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new UpdateListCommand(Guid.NewGuid(), TestData.UpdateList()), CancellationToken.None));
        Assert.Equal(401, error.StatusCode);
    }

    [Fact]
    public async Task Handle_OtherOwnersOrDeletedList_ThrowsNotFound()
    {
        // Arrange
        var foreign = TestData.List(Guid.NewGuid());
        var deleted = TestData.List(OwnerId, deletedAtUtc: TestData.Now);
        var db = TestDb.Create(lists: [foreign, deleted]);
        var handler = new UpdateListHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateListCommand(foreign.Id, TestData.UpdateList()), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateListCommand(deleted.Id, TestData.UpdateList()), CancellationToken.None));
        db.VerifySaved(Times.Never());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_BlankName_ThrowsBadRequest(string name)
    {
        var list = TestData.List(OwnerId);
        var db = TestDb.Create(lists: [list]);
        var handler = new UpdateListHandler(db.Object, new FakeCurrentUser(OwnerId));

        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new UpdateListCommand(list.Id, TestData.UpdateList(name)), CancellationToken.None));
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_DuplicateNameForSameOwner_ThrowsBadRequest_AndDoesNotSave()
    {
        // Arrange
        var target = TestData.List(OwnerId, name: "Target", isDefault: false);
        var existing = TestData.List(OwnerId, name: "Groceries", isDefault: false);
        var db = TestDb.Create(lists: [target, existing]);
        var handler = new UpdateListHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act & Assert
        var error = await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new UpdateListCommand(target.Id, TestData.UpdateList("  groceries  ")), CancellationToken.None));

        Assert.Equal("A list with this name already exists.", error.Message);
        Assert.Equal("Target", target.Name);
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_NameMatchingDeletedListOrOwnCurrentName_SavesList()
    {
        // Arrange
        var target = TestData.List(OwnerId, name: "Tasks", isDefault: false);
        var deleted = TestData.List(OwnerId, name: "Groceries", isDefault: false, deletedAtUtc: TestData.Now);
        var db = TestDb.Create(lists: [target, deleted]);
        var handler = new UpdateListHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act
        var sameName = await handler.Handle(
            new UpdateListCommand(target.Id, TestData.UpdateList("tasks")), CancellationToken.None);
        var reusedDeletedName = await handler.Handle(
            new UpdateListCommand(target.Id, TestData.UpdateList("Groceries")), CancellationToken.None);

        // Assert
        Assert.Equal("tasks", sameName.Name);
        Assert.Equal("Groceries", reusedDeletedName.Name);
        db.VerifySaved(Times.Exactly(2));
    }

    [Fact]
    public async Task Handle_CannotUnmarkDefaultList()
    {
        // Arrange
        var list = TestData.List(OwnerId, isDefault: true);
        var db = TestDb.Create(lists: [list]);
        var handler = new UpdateListHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act & Assert
        var error = await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new UpdateListCommand(list.Id, TestData.UpdateList("Renamed", isDefault: false)), CancellationToken.None));

        Assert.Equal(400, error.StatusCode);
        Assert.True(list.IsDefault);
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_PromoteDefault_DemotesPreviousDefaultOfSameOwner()
    {
        // Arrange
        var oldDefault = TestData.List(OwnerId, name: "Old", isDefault: true);
        var target = TestData.List(OwnerId, name: "Target", isDefault: false);
        var otherOwnerDefault = TestData.List(Guid.NewGuid(), isDefault: true);
        var db = TestDb.Create(lists: [oldDefault, target, otherOwnerDefault]);
        var handler = new UpdateListHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act
        var payload = await handler.Handle(
            new UpdateListCommand(target.Id, TestData.UpdateList("  Renamed  ", isDefault: true)), CancellationToken.None);

        // Assert
        Assert.Equal("Renamed", payload.Name);
        Assert.True(payload.IsDefault);
        Assert.False(oldDefault.IsDefault);
        Assert.True(otherOwnerDefault.IsDefault);
        db.VerifySaved(Times.Once());
    }
}
