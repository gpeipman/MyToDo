using MyToDo.Application.Common;
using MyToDo.Application.Subtasks;
using MyToDo.UnitTests.TestSupport;
using Moq;
using Xunit;

namespace MyToDo.UnitTests.Subtasks;

public sealed class DeleteSubtaskHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid TaskId = Guid.NewGuid();

    [Fact]
    public async Task Handle_Unauthenticated_ThrowsUnauthorized()
    {
        var handler = new DeleteSubtaskHandler(TestDb.Create().Object, new FakeCurrentUser(OwnerId, false));

        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new DeleteSubtaskCommand(TaskId, Guid.NewGuid()), CancellationToken.None));
        Assert.Equal(401, error.StatusCode);
    }

    [Fact]
    public async Task Handle_RequiresMatchingTaskStepOwner()
    {
        var step = TestData.Subtask(OwnerId, TaskId);
        var foreign = TestData.Subtask(Guid.NewGuid(), TaskId);
        var db = TestDb.Create(subtasks: [step, foreign]);
        var handler = new DeleteSubtaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteSubtaskCommand(TaskId, Guid.NewGuid()), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteSubtaskCommand(Guid.NewGuid(), step.Id), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteSubtaskCommand(TaskId, foreign.Id), CancellationToken.None));
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_SoftDeletes_AndIsIdempotent()
    {
        // Arrange
        var step = TestData.Subtask(OwnerId, TaskId);
        var deletedAt = TestData.Now.AddDays(-1);
        var alreadyDeleted = TestData.Subtask(OwnerId, TaskId, deletedAtUtc: deletedAt);
        var db = TestDb.Create(subtasks: [step, alreadyDeleted]);
        var handler = new DeleteSubtaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act
        var payload = await handler.Handle(new DeleteSubtaskCommand(TaskId, step.Id), CancellationToken.None);
        var repeated = await handler.Handle(new DeleteSubtaskCommand(TaskId, alreadyDeleted.Id), CancellationToken.None);

        // Assert
        Assert.NotNull(step.DeletedAtUtc);
        Assert.Equal(step.DeletedAtUtc, payload.DeletedAtUtc);
        Assert.Equal(deletedAt, repeated.DeletedAtUtc);
        db.VerifySaved(Times.Once());
    }
}
