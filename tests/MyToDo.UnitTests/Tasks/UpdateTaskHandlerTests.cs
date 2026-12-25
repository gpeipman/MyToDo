using MyToDo.Application.Common;
using MyToDo.Application.Tasks;
using MyToDo.UnitTests.TestSupport;
using Moq;
using Xunit;

namespace MyToDo.UnitTests.Tasks;

public sealed class UpdateTaskHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid ListId = Guid.NewGuid();

    [Fact]
    public async Task Handle_Unauthenticated_ThrowsUnauthorized()
    {
        var handler = new UpdateTaskHandler(TestDb.Create().Object, new FakeCurrentUser(OwnerId, false));

        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new UpdateTaskCommand(Guid.NewGuid(), TestData.UpdateTask()), CancellationToken.None));
        Assert.Equal(401, error.StatusCode);
    }

    [Fact]
    public async Task Handle_OtherOwnersOrDeletedTask_ThrowsNotFound()
    {
        var foreign = TestData.Task(Guid.NewGuid(), ListId);
        var deleted = TestData.Task(OwnerId, ListId, deletedAtUtc: TestData.Now);
        var db = TestDb.Create(tasks: [foreign, deleted]);
        var handler = new UpdateTaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateTaskCommand(foreign.Id, TestData.UpdateTask()), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateTaskCommand(deleted.Id, TestData.UpdateTask()), CancellationToken.None));
        db.VerifySaved(Times.Never());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_BlankTitle_ThrowsBadRequest(string title)
    {
        var task = TestData.Task(OwnerId, ListId);
        var db = TestDb.Create(tasks: [task]);
        var handler = new UpdateTaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new UpdateTaskCommand(task.Id, TestData.UpdateTask(title: title)), CancellationToken.None));
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_ValidRequest_UpdatesFields_AndMovesToOwnActiveList()
    {
        // Arrange
        var task = TestData.Task(OwnerId, ListId, isImportant: true, myDay: true, position: 5);
        var target = TestData.List(OwnerId, name: "Work");
        var db = TestDb.Create(lists: [target], tasks: [task]);
        var handler = new UpdateTaskHandler(db.Object, new FakeCurrentUser(OwnerId));
        var due = TestData.Now.AddDays(1);

        // Act
        var payload = await handler.Handle(new UpdateTaskCommand(task.Id,
            TestData.UpdateTask(target.Id.ToString(), "  Updated  ", "Notes", due, isCompleted: true, position: 2)),
            CancellationToken.None);

        // Assert
        Assert.Equal(target.Id, task.ListId);
        Assert.Equal("Updated", task.Title);
        Assert.Equal("Notes", task.Notes);
        Assert.Equal(due, task.DueAtUtc);
        Assert.False(task.IsImportant);
        Assert.False(task.MyDay);
        Assert.Equal(2, task.Position);
        Assert.True(task.IsCompleted);
        Assert.NotNull(task.CompletedAtUtc);
        Assert.Equal(target.Id.ToString(), payload.ListId);
        db.VerifySaved(Times.Once());
    }

    [Fact]
    public async Task Handle_UnavailableTargetList_ThrowsBadRequest()
    {
        // Arrange
        var task = TestData.Task(OwnerId, ListId);
        var foreign = TestData.List(Guid.NewGuid());
        var deleted = TestData.List(OwnerId, deletedAtUtc: TestData.Now);
        var db = TestDb.Create(lists: [foreign, deleted], tasks: [task]);
        var handler = new UpdateTaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new UpdateTaskCommand(task.Id, TestData.UpdateTask(listId: foreign.Id.ToString())), CancellationToken.None));
        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new UpdateTaskCommand(task.Id, TestData.UpdateTask(listId: deleted.Id.ToString())), CancellationToken.None));
        Assert.Equal(ListId, task.ListId);
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_CompletionState_IsServerOwned()
    {
        // Arrange
        var keep = TestData.Task(OwnerId, ListId, isCompleted: true, completedAtUtc: TestData.Now.AddDays(-1));
        var reopen = TestData.Task(OwnerId, ListId, isCompleted: true, completedAtUtc: TestData.Now.AddDays(-1));
        var db = TestDb.Create(tasks: [keep, reopen]);
        var handler = new UpdateTaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act
        await handler.Handle(new UpdateTaskCommand(keep.Id, TestData.UpdateTask(isCompleted: true)), CancellationToken.None);
        await handler.Handle(new UpdateTaskCommand(reopen.Id, TestData.UpdateTask(isCompleted: false)), CancellationToken.None);

        // Assert
        Assert.Equal(TestData.Now.AddDays(-1), keep.CompletedAtUtc);
        Assert.False(reopen.IsCompleted);
        Assert.Null(reopen.CompletedAtUtc);
    }
}
