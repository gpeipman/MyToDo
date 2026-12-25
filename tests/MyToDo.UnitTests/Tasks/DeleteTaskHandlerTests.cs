using MyToDo.Application.Common;
using MyToDo.Application.Tasks;
using MyToDo.UnitTests.TestSupport;
using Moq;
using Xunit;

namespace MyToDo.UnitTests.Tasks;

public sealed class DeleteTaskHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid ListId = Guid.NewGuid();

    [Fact]
    public async Task Handle_Unauthenticated_ThrowsUnauthorized()
    {
        var handler = new DeleteTaskHandler(TestDb.Create().Object, new FakeCurrentUser(OwnerId, false));

        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new DeleteTaskCommand(Guid.NewGuid()), CancellationToken.None));
        Assert.Equal(401, error.StatusCode);
    }

    [Fact]
    public async Task Handle_OtherOwnersTask_ThrowsNotFound()
    {
        var foreign = TestData.Task(Guid.NewGuid(), ListId);
        var db = TestDb.Create(tasks: [foreign]);
        var handler = new DeleteTaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteTaskCommand(foreign.Id), CancellationToken.None));
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_SoftDeletes_AndIsIdempotent()
    {
        // Arrange
        var task = TestData.Task(OwnerId, ListId);
        var deletedAt = TestData.Now.AddDays(-2);
        var alreadyDeleted = TestData.Task(OwnerId, ListId, deletedAtUtc: deletedAt);
        var db = TestDb.Create(tasks: [task, alreadyDeleted]);
        var handler = new DeleteTaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act
        var payload = await handler.Handle(new DeleteTaskCommand(task.Id), CancellationToken.None);
        var repeated = await handler.Handle(new DeleteTaskCommand(alreadyDeleted.Id), CancellationToken.None);

        // Assert
        Assert.NotNull(task.DeletedAtUtc);
        Assert.Equal(task.DeletedAtUtc, payload.DeletedAtUtc);
        Assert.Equal(deletedAt, repeated.DeletedAtUtc);
        db.VerifySaved(Times.Once());
    }
}
