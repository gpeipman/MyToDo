using MyToDo.Application.Common;
using MyToDo.Application.Lists;
using MyToDo.UnitTests.TestSupport;
using Xunit;

namespace MyToDo.UnitTests.Lists;

public sealed class GetListsHandlerSyncTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();

    [Fact]
    public async Task Handle_ChangedSince_ReturnsChangedIncludingDeleted()
    {
        var since = TestData.Now;
        var changed = TestData.List(OwnerId, name: "Changed");
        changed.UpdatedAtUtc = since.AddMinutes(1);
        var deletedChanged = TestData.List(OwnerId, name: "Deleted", deletedAtUtc: since.AddMinutes(2));
        deletedChanged.UpdatedAtUtc = since.AddMinutes(2);
        var old = TestData.List(OwnerId, name: "Old");
        old.UpdatedAtUtc = since.AddMinutes(-1);
        var db = TestDb.Create(lists: [changed, deletedChanged, old]);
        var handler = new GetListsHandler(db.Object, new FakeCurrentUser(OwnerId));

        var result = await handler.Handle(new GetListsQuery(since), CancellationToken.None);

        var expected = new[] { changed.Id.ToString(), deletedChanged.Id.ToString() }.OrderBy(x => x);
        var actual = result.Select(l => l.Id).OrderBy(x => x);
        Assert.Equal(expected, actual);
    }
}
