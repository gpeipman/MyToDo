using MyToDo.Application.Common;
using MyToDo.Application.Subtasks;
using MyToDo.UnitTests.TestSupport;
using Xunit;

namespace MyToDo.UnitTests.Subtasks;

public sealed class GetSubtasksHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid TaskId = Guid.NewGuid();

    [Fact]
    public async Task Handle_Unauthenticated_ThrowsUnauthorized()
    {
        var handler = new GetSubtasksHandler(TestDb.Create().Object, new FakeCurrentUser(OwnerId, false));

        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new GetSubtasksQuery(), CancellationToken.None));
        Assert.Equal(401, error.StatusCode);
    }

    [Fact]
    public async Task Handle_ReturnsOnlyOwnActiveSubtasks_Ordered()
    {
        var mineSecond = TestData.Subtask(OwnerId, TaskId, title: "B", position: 2);
        var mineFirst = TestData.Subtask(OwnerId, TaskId, title: "A", position: 1);
        var foreign = TestData.Subtask(Guid.NewGuid(), TaskId, title: "Foreign");
        var deleted = TestData.Subtask(OwnerId, TaskId, title: "Deleted", deletedAtUtc: TestData.Now);
        var db = TestDb.Create(subtasks: [mineSecond, foreign, deleted, mineFirst]);
        var handler = new GetSubtasksHandler(db.Object, new FakeCurrentUser(OwnerId));

        var result = await handler.Handle(new GetSubtasksQuery(), CancellationToken.None);

        Assert.Equal([mineFirst.Id.ToString(), mineSecond.Id.ToString()], result.Select(s => s.Id));
    }

    [Fact]
    public async Task Handle_ChangedSince_ReturnsChangedIncludingDeleted()
    {
        var since = TestData.Now;
        var changed = TestData.Subtask(OwnerId, TaskId, title: "Changed");
        changed.UpdatedAtUtc = since.AddMinutes(1);
        var deletedChanged = TestData.Subtask(OwnerId, TaskId, title: "Deleted changed", deletedAtUtc: since.AddMinutes(2));
        deletedChanged.UpdatedAtUtc = since.AddMinutes(2);
        var old = TestData.Subtask(OwnerId, TaskId, title: "Old");
        old.UpdatedAtUtc = since.AddMinutes(-5);
        var db = TestDb.Create(subtasks: [changed, deletedChanged, old]);
        var handler = new GetSubtasksHandler(db.Object, new FakeCurrentUser(OwnerId));

        var result = await handler.Handle(new GetSubtasksQuery(since), CancellationToken.None);

        var expected = new[] { changed.Id.ToString(), deletedChanged.Id.ToString() }.OrderBy(x => x);
        var actual = result.Select(s => s.Id).OrderBy(x => x);
        Assert.Equal(expected, actual);
    }
}
