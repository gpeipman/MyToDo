using MyToDo.Application.Common;
using MyToDo.Application.Tasks;
using MyToDo.UnitTests.TestSupport;
using Moq;
using Xunit;

namespace MyToDo.UnitTests.Tasks;

public sealed class ReopenTaskHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid ListId = Guid.NewGuid();

    [Fact]
    public async Task Handle_Unauthenticated_ThrowsUnauthorized()
    {
        var handler = new ReopenTaskHandler(TestDb.Create().Object, new FakeCurrentUser(OwnerId, false));

        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new ReopenTaskCommand(Guid.NewGuid()), CancellationToken.None));
        Assert.Equal(401, error.StatusCode);
    }

    [Fact]
    public async Task Handle_OtherOwnersOrDeletedTask_ThrowsNotFound()
    {
        var foreign = TestData.Task(Guid.NewGuid(), ListId, isCompleted: true);
        var deleted = TestData.Task(OwnerId, ListId, isCompleted: true, deletedAtUtc: TestData.Now);
        var db = TestDb.Create(tasks: [foreign, deleted]);
        var handler = new ReopenTaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new ReopenTaskCommand(foreign.Id), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new ReopenTaskCommand(deleted.Id), CancellationToken.None));
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_ReopensTask_AndClearsTimestamp()
    {
        // Arrange
        var task = TestData.Task(OwnerId, ListId, isCompleted: true, completedAtUtc: TestData.Now.AddDays(-1));
        var db = TestDb.Create(tasks: [task]);
        var handler = new ReopenTaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act
        var payload = await handler.Handle(new ReopenTaskCommand(task.Id), CancellationToken.None);

        // Assert
        Assert.False(task.IsCompleted);
        Assert.Null(task.CompletedAtUtc);
        Assert.False(payload.IsCompleted);
        Assert.Null(payload.CompletedAtUtc);
        db.VerifySaved(Times.Once());
    }
}
