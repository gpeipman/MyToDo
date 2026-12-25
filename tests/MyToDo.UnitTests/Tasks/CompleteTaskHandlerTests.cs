using MyToDo.Application.Common;
using MyToDo.Application.Tasks;
using MyToDo.UnitTests.TestSupport;
using Moq;
using Xunit;

namespace MyToDo.UnitTests.Tasks;

public sealed class CompleteTaskHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid ListId = Guid.NewGuid();

    [Fact]
    public async Task Handle_Unauthenticated_ThrowsUnauthorized()
    {
        var handler = new CompleteTaskHandler(TestDb.Create().Object, new FakeCurrentUser(OwnerId, false));

        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new CompleteTaskCommand(Guid.NewGuid()), CancellationToken.None));
        Assert.Equal(401, error.StatusCode);
    }

    [Fact]
    public async Task Handle_OtherOwnersOrDeletedTask_ThrowsNotFound()
    {
        var foreign = TestData.Task(Guid.NewGuid(), ListId);
        var deleted = TestData.Task(OwnerId, ListId, deletedAtUtc: TestData.Now);
        var db = TestDb.Create(tasks: [foreign, deleted]);
        var handler = new CompleteTaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new CompleteTaskCommand(foreign.Id), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new CompleteTaskCommand(deleted.Id), CancellationToken.None));
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_CompletesTask_AndSetsTimestamp()
    {
        // Arrange
        var task = TestData.Task(OwnerId, ListId, title: "Keep me");
        var db = TestDb.Create(tasks: [task]);
        var handler = new CompleteTaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act
        var payload = await handler.Handle(new CompleteTaskCommand(task.Id), CancellationToken.None);

        // Assert
        Assert.True(task.IsCompleted);
        Assert.NotNull(task.CompletedAtUtc);
        Assert.Equal("Keep me", task.Title);
        Assert.True(payload.IsCompleted);
        Assert.Equal(task.CompletedAtUtc, payload.CompletedAtUtc);
        db.VerifySaved(Times.Once());
    }
}
