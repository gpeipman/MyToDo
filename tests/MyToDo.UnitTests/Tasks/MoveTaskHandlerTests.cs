using MyToDo.Application.Common;
using MyToDo.Application.Dtos;
using MyToDo.Application.Tasks;
using MyToDo.UnitTests.TestSupport;
using Moq;
using Xunit;

namespace MyToDo.UnitTests.Tasks;

public sealed class MoveTaskHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid ListId = Guid.NewGuid();

    [Fact]
    public async Task Handle_Unauthenticated_ThrowsUnauthorized()
    {
        var handler = new MoveTaskHandler(TestDb.Create().Object, new FakeCurrentUser(OwnerId, false));

        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new MoveTaskCommand(Guid.NewGuid(), new MoveTaskRequest(Guid.NewGuid().ToString())),
                CancellationToken.None));
        Assert.Equal(401, error.StatusCode);
    }

    [Fact]
    public async Task Handle_OtherOwnersOrDeletedTask_ThrowsNotFound()
    {
        var foreign = TestData.Task(Guid.NewGuid(), ListId);
        var deleted = TestData.Task(OwnerId, ListId, deletedAtUtc: TestData.Now);
        var target = TestData.List(OwnerId);
        var db = TestDb.Create(lists: [target], tasks: [foreign, deleted]);
        var handler = new MoveTaskHandler(db.Object, new FakeCurrentUser(OwnerId));
        var request = new MoveTaskRequest(target.Id.ToString());

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(new MoveTaskCommand(foreign.Id, request), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(new MoveTaskCommand(deleted.Id, request), CancellationToken.None));
        db.VerifySaved(Times.Never());
    }

    [Theory]
    [InlineData("not-a-guid", 400)]
    [InlineData("foreign", 400)]
    [InlineData("deleted", 400)]
    public async Task Handle_UnavailableTargetList_ThrowsBadRequest(string kind, int statusCode)
    {
        // Arrange
        var task = TestData.Task(OwnerId, ListId);
        var targetId = kind switch
        {
            "foreign" => TestData.List(Guid.NewGuid()).Id,
            "deleted" => TestData.List(OwnerId, deletedAtUtc: TestData.Now).Id,
            _ => Guid.Empty
        };
        var lists = new[]
        {
            TestData.List(Guid.NewGuid()),
            TestData.List(OwnerId, deletedAtUtc: TestData.Now)
        };
        var db = TestDb.Create(lists: lists, tasks: [task]);
        var handler = new MoveTaskHandler(db.Object, new FakeCurrentUser(OwnerId));
        var listValue = kind == "not-a-guid" ? kind : targetId.ToString();

        // Act & Assert
        var error = await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new MoveTaskCommand(task.Id, new MoveTaskRequest(listValue)), CancellationToken.None));
        Assert.Equal(statusCode, error.StatusCode);
        Assert.Equal(ListId, task.ListId);
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_MovesTaskToOwnActiveList()
    {
        // Arrange
        var task = TestData.Task(OwnerId, ListId);
        var target = TestData.List(OwnerId, name: "Work");
        var db = TestDb.Create(lists: [target], tasks: [task]);
        var handler = new MoveTaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act
        var payload = await handler.Handle(new MoveTaskCommand(task.Id, new MoveTaskRequest(target.Id.ToString())),
            CancellationToken.None);

        // Assert
        Assert.Equal(target.Id, task.ListId);
        Assert.Equal(target.Id.ToString(), payload.ListId);
        db.VerifySaved(Times.Once());
    }
}
