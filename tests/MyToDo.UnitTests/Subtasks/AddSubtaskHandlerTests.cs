using MyToDo.Application.Common;
using MyToDo.Application.Subtasks;
using MyToDo.UnitTests.TestSupport;
using Moq;
using Xunit;

namespace MyToDo.UnitTests.Subtasks;

public sealed class AddSubtaskHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid ListId = Guid.NewGuid();

    [Fact]
    public async Task Handle_Unauthenticated_ThrowsUnauthorized()
    {
        var handler = new AddSubtaskHandler(TestDb.Create().Object, new FakeCurrentUser(OwnerId, false));

        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new AddSubtaskCommand(Guid.NewGuid(), TestData.CreateSubtask()), CancellationToken.None));
        Assert.Equal(401, error.StatusCode);
    }

    [Fact]
    public async Task Handle_MissingDeletedOrOtherOwnersTask_ThrowsNotFound()
    {
        var foreign = TestData.Task(Guid.NewGuid(), ListId);
        var deleted = TestData.Task(OwnerId, ListId, deletedAtUtc: TestData.Now);
        var db = TestDb.Create(tasks: [foreign, deleted]);
        var handler = new AddSubtaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new AddSubtaskCommand(Guid.NewGuid(), TestData.CreateSubtask()), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new AddSubtaskCommand(foreign.Id, TestData.CreateSubtask()), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new AddSubtaskCommand(deleted.Id, TestData.CreateSubtask()), CancellationToken.None));
        db.VerifySaved(Times.Never());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_BlankTitle_ThrowsBadRequest(string title)
    {
        var task = TestData.Task(OwnerId, ListId);
        var db = TestDb.Create(tasks: [task]);
        var handler = new AddSubtaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new AddSubtaskCommand(task.Id, TestData.CreateSubtask(title)), CancellationToken.None));
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_AddsSubtask_AndAppliesDefaults()
    {
        // Arrange
        var task = TestData.Task(OwnerId, ListId);
        var db = TestDb.Create(tasks: [task]);
        var handler = new AddSubtaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act
        var payload = await handler.Handle(
            new AddSubtaskCommand(task.Id, TestData.CreateSubtask("  Check fridge  ")), CancellationToken.None);

        // Assert
        var subtask = Assert.Single(db.Object.Subtasks);
        Assert.Equal(OwnerId, subtask.OwnerId);
        Assert.Equal(task.Id, subtask.TaskId);
        Assert.Equal("Check fridge", subtask.Title);
        Assert.False(subtask.IsCompleted);
        Assert.Equal(0, subtask.Position);
        Assert.Equal(subtask.Id.ToString(), payload.Id);
        db.VerifySaved(Times.Once());
    }
}
