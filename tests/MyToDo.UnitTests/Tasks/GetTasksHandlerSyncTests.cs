using MyToDo.Application.Common;
using MyToDo.Application.Tasks;
using MyToDo.Domain.Entities;
using MyToDo.UnitTests.TestSupport;
using Xunit;

namespace MyToDo.UnitTests.Tasks;

public sealed class GetTasksHandlerSyncTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid ListId = Guid.NewGuid();

    [Fact]
    public async Task Handle_ChangedSince_ReturnsChangedIncludingDeleted_WithoutViewFiltering()
    {
        var since = TestData.Now;
        var changed = TestData.Task(OwnerId, ListId, title: "Changed", isCompleted: false);
        changed.UpdatedAtUtc = since.AddMinutes(1);
        var deletedChanged = TestData.Task(OwnerId, ListId, title: "Deleted", deletedAtUtc: since.AddMinutes(2));
        deletedChanged.UpdatedAtUtc = since.AddMinutes(2);
        var old = TestData.Task(OwnerId, ListId, title: "Old");
        old.UpdatedAtUtc = since.AddMinutes(-1);
        var db = TestDb.Create(tasks: [changed, deletedChanged, old]);
        var handler = new GetTasksHandler(db.Object, new FakeCurrentUser(OwnerId));

        // view would normally exclude non-completed? completed view excludes active; delta should still return changed records.
        var result = await handler.Handle(new GetTasksQuery(null, "completed", null, null, since), CancellationToken.None);

        var expected = new[] { changed.Id.ToString(), deletedChanged.Id.ToString() }.OrderBy(x => x);
        var actual = result.Select(t => t.Id).OrderBy(x => x);
        Assert.Equal(expected, actual);
    }
}
