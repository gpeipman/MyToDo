using MyToDo.Application.Common;
using MyToDo.Application.Subtasks;
using MyToDo.UnitTests.TestSupport;
using Moq;
using Xunit;

namespace MyToDo.UnitTests.Subtasks;

public sealed class UpdateSubtaskHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid ListId = Guid.NewGuid();
    private static readonly Guid TaskId = Guid.NewGuid();

    [Fact]
    public async Task Handle_Unauthenticated_ThrowsUnauthorized()
    {
        var handler = new UpdateSubtaskHandler(TestDb.Create().Object, new FakeCurrentUser(OwnerId, false));

        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new UpdateSubtaskCommand(TaskId, Guid.NewGuid(), TestData.UpdateSubtask()), CancellationToken.None));
        Assert.Equal(401, error.StatusCode);
    }

    [Fact]
    public async Task Handle_RequiresMatchingTaskStepOwnerAndActiveState()
    {
        // Arrange
        var step = TestData.Subtask(OwnerId, TaskId, isCompleted: true, position: 2);
        var wrongTask = TestData.Subtask(OwnerId, Guid.NewGuid());
        var foreign = TestData.Subtask(Guid.NewGuid(), TaskId);
        var deleted = TestData.Subtask(OwnerId, TaskId, deletedAtUtc: TestData.Now);
        var db = TestDb.Create(subtasks: [step, wrongTask, foreign, deleted]);
        var handler = new UpdateSubtaskHandler(db.Object, new FakeCurrentUser(OwnerId));
        var request = TestData.UpdateSubtask();

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateSubtaskCommand(TaskId, Guid.NewGuid(), request), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateSubtaskCommand(Guid.NewGuid(), step.Id, request), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateSubtaskCommand(TaskId, foreign.Id, request), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateSubtaskCommand(TaskId, deleted.Id, request), CancellationToken.None));
        db.VerifySaved(Times.Never());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_BlankTitle_ThrowsBadRequest(string title)
    {
        var step = TestData.Subtask(OwnerId, TaskId);
        var db = TestDb.Create(subtasks: [step]);
        var handler = new UpdateSubtaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new UpdateSubtaskCommand(TaskId, step.Id, TestData.UpdateSubtask(title)), CancellationToken.None));
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_NullFlags_PreserveExistingValues()
    {
        // Arrange
        var step = TestData.Subtask(OwnerId, TaskId, title: "Old", isCompleted: true, position: 4);
        var db = TestDb.Create(subtasks: [step]);
        var handler = new UpdateSubtaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act
        var payload = await handler.Handle(
            new UpdateSubtaskCommand(TaskId, step.Id, TestData.UpdateSubtask("  New  ")), CancellationToken.None);

        // Assert
        Assert.Equal("New", step.Title);
        Assert.True(step.IsCompleted);
        Assert.Equal(4, step.Position);
        Assert.Equal("New", payload.Title);
        db.VerifySaved(Times.Once());
    }
}
