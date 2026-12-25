using MyToDo.Application.Common;
using MyToDo.Application.Lists;
using MyToDo.UnitTests.TestSupport;
using Moq;
using Xunit;

namespace MyToDo.UnitTests.Lists;

public sealed class DeleteListHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();

    [Fact]
    public async Task Handle_Unauthenticated_ThrowsUnauthorized()
    {
        var handler = new DeleteListHandler(TestDb.Create().Object, new FakeCurrentUser(OwnerId, false));

        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new DeleteListCommand(Guid.NewGuid()), CancellationToken.None));
        Assert.Equal(401, error.StatusCode);
    }

    [Fact]
    public async Task Handle_OtherOwnersList_ThrowsNotFound()
    {
        var foreign = TestData.List(Guid.NewGuid());
        var db = TestDb.Create(lists: [foreign]);
        var handler = new DeleteListHandler(db.Object, new FakeCurrentUser(OwnerId));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteListCommand(foreign.Id), CancellationToken.None));
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_LastList_ThrowsBadRequest()
    {
        // Arrange
        var only = TestData.List(OwnerId);
        var db = TestDb.Create(lists: [only]);
        var handler = new DeleteListHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new DeleteListCommand(only.Id), CancellationToken.None));
        Assert.Null(only.DeletedAtUtc);
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_DefaultList_SoftDeletesAndPromotesEarliestRemaining()
    {
        // Arrange
        var older = TestData.List(OwnerId, name: "Older", isDefault: false, createdAtUtc: TestData.Now.AddDays(-2));
        var newer = TestData.List(OwnerId, name: "Newer", isDefault: false, createdAtUtc: TestData.Now.AddDays(-1));
        var current = TestData.List(OwnerId, name: "Current", isDefault: true, createdAtUtc: TestData.Now);
        var db = TestDb.Create(lists: [older, newer, current]);
        var handler = new DeleteListHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act
        var payload = await handler.Handle(new DeleteListCommand(current.Id), CancellationToken.None);

        // Assert
        Assert.NotNull(payload.DeletedAtUtc);
        Assert.NotNull(current.DeletedAtUtc);
        Assert.False(current.IsDefault);
        Assert.True(older.IsDefault);
        Assert.False(newer.IsDefault);
        db.VerifySaved(Times.Once());
    }

    [Fact]
    public async Task Handle_AlreadyDeletedList_IsIdempotent()
    {
        // Arrange
        var deletedAt = TestData.Now.AddDays(-1);
        var deleted = TestData.List(OwnerId, deletedAtUtc: deletedAt);
        var other = TestData.List(OwnerId, isDefault: true);
        var db = TestDb.Create(lists: [deleted, other]);
        var handler = new DeleteListHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act
        var payload = await handler.Handle(new DeleteListCommand(deleted.Id), CancellationToken.None);

        // Assert
        Assert.Equal(deletedAt, payload.DeletedAtUtc);
        db.VerifySaved(Times.Never());
    }
}
