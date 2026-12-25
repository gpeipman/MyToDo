using MyToDo.Application.Common;
using MyToDo.UnitTests.TestSupport;
using Xunit;

namespace MyToDo.UnitTests.Common;

public sealed class EntityLookupTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid ListId = Guid.NewGuid();
    private static readonly Guid TaskId = Guid.NewGuid();

    [Fact]
    public async Task FindList_ReturnsOnlyOwnersList()
    {
        var mine = TestData.List(OwnerId, id: ListId);
        var foreign = TestData.List(Guid.NewGuid(), id: ListId);
        var db = TestDb.Create(lists: [foreign, mine]);

        Assert.Same(mine, await EntityLookup.FindList(db.Object, OwnerId, ListId, CancellationToken.None));
        Assert.Null(await EntityLookup.FindList(db.Object, Guid.NewGuid(), ListId, CancellationToken.None));
    }

    [Fact]
    public async Task FindTask_ReturnsOnlyOwnersTask()
    {
        var mine = TestData.Task(OwnerId, ListId, id: TaskId);
        var foreign = TestData.Task(Guid.NewGuid(), ListId, id: TaskId);
        var db = TestDb.Create(tasks: [foreign, mine]);

        Assert.Same(mine, await EntityLookup.FindTask(db.Object, OwnerId, TaskId, CancellationToken.None));
        Assert.Null(await EntityLookup.FindTask(db.Object, Guid.NewGuid(), TaskId, CancellationToken.None));
    }

    [Fact]
    public async Task DefaultList_PrefersDefaultThenEarliestCreated_AndExcludesDeleted()
    {
        var deletedDefault = TestData.List(OwnerId, name: "Deleted default", isDefault: true,
            createdAtUtc: TestData.Now.AddDays(-5), deletedAtUtc: TestData.Now);
        var earlier = TestData.List(OwnerId, name: "Earlier", isDefault: false, createdAtUtc: TestData.Now.AddDays(-2));
        var laterDefault = TestData.List(OwnerId, name: "Later default", isDefault: true, createdAtUtc: TestData.Now.AddDays(-1));
        var foreignDefault = TestData.List(Guid.NewGuid(), name: "Foreign", isDefault: true, createdAtUtc: TestData.Now.AddDays(-10));
        var db = TestDb.Create(lists: [foreignDefault, deletedDefault, earlier, laterDefault]);

        Assert.Same(laterDefault, await EntityLookup.DefaultList(db.Object, OwnerId, CancellationToken.None));
    }

    [Fact]
    public async Task DefaultList_FallsBackToEarliestActiveList()
    {
        var later = TestData.List(OwnerId, name: "Later", createdAtUtc: TestData.Now.AddDays(-1));
        var earliest = TestData.List(OwnerId, name: "Earliest", createdAtUtc: TestData.Now.AddDays(-3));
        var db = TestDb.Create(lists: [later, earliest]);

        Assert.Same(earliest, await EntityLookup.DefaultList(db.Object, OwnerId, CancellationToken.None));
    }

    [Fact]
    public async Task DefaultList_ReturnsNull_WhenNoActiveLists()
    {
        var deleted = TestData.List(OwnerId, deletedAtUtc: TestData.Now);
        var db = TestDb.Create(lists: [deleted]);

        Assert.Null(await EntityLookup.DefaultList(db.Object, OwnerId, CancellationToken.None));
    }
}
