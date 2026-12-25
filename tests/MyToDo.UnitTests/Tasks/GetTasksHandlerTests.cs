using MyToDo.Application.Common;
using MyToDo.Application.Tasks;
using MyToDo.Domain.Entities;
using MyToDo.UnitTests.TestSupport;
using Xunit;

namespace MyToDo.UnitTests.Tasks;

public sealed class GetTasksHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid ListId = Guid.NewGuid();
    private static readonly Guid OtherListId = Guid.NewGuid();

    private static GetTasksQuery Query(string? listId = null, string? view = null, string? search = null, string? sort = null) =>
        new(listId, view, search, sort);

    private static GetTasksHandler Handler(params TaskItem[] tasks)
    {
        var db = TestDb.Create(tasks: tasks);
        return new GetTasksHandler(db.Object, new FakeCurrentUser(OwnerId));
    }

    [Fact]
    public async Task Handle_Unauthenticated_ThrowsUnauthorized()
    {
        var handler = new GetTasksHandler(TestDb.Create().Object, new FakeCurrentUser(OwnerId, false));

        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(Query(), CancellationToken.None));
        Assert.Equal(401, error.StatusCode);
    }

    [Fact]
    public async Task Handle_InvalidListIdOrUnknownView_ThrowsBadRequest()
    {
        await Assert.ThrowsAsync<BadRequestException>(() => Handler().Handle(Query(listId: "bad"), CancellationToken.None));
        await Assert.ThrowsAsync<BadRequestException>(() => Handler().Handle(Query(view: "archive"), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_FiltersByOwner_AndExcludesDeleted()
    {
        // Arrange
        var mine = TestData.Task(OwnerId, ListId, title: "Mine", position: 1);
        var foreign = TestData.Task(Guid.NewGuid(), ListId, title: "Foreign", position: 0);
        var deleted = TestData.Task(OwnerId, ListId, title: "Deleted", position: 0, deletedAtUtc: TestData.Now);

        // Act
        var result = await Handler(mine, foreign, deleted).Handle(Query(), CancellationToken.None);

        // Assert
        var payload = Assert.Single(result);
        Assert.Equal(mine.Id.ToString(), payload.Id);
    }

    [Fact]
    public async Task Handle_FiltersByListId()
    {
        var inList = TestData.Task(OwnerId, ListId, title: "In list", position: 1);
        var inOther = TestData.Task(OwnerId, OtherListId, title: "Other list", position: 2);

        var result = await Handler(inList, inOther).Handle(Query(listId: ListId.ToString()), CancellationToken.None);

        Assert.Equal([inList.Id.ToString()], result.Select(t => t.Id));
    }

    [Theory]
    [InlineData("my-day")]
    [InlineData("myday")]
    public async Task Handle_MyDayView_ReturnsOnlyMyDayTasks(string view)
    {
        var flagged = TestData.Task(OwnerId, ListId, title: "My day", myDay: true);
        var other = TestData.Task(OwnerId, ListId, title: "Not my day");

        var result = await Handler(flagged, other).Handle(Query(view: view), CancellationToken.None);

        Assert.Equal([flagged.Id.ToString()], result.Select(t => t.Id));
    }

    [Fact]
    public async Task Handle_SmartViews_FilterCorrectly()
    {
        var important = TestData.Task(OwnerId, ListId, title: "Important", isImportant: true, position: 1);
        var planned = TestData.Task(OwnerId, ListId, title: "Planned", dueAtUtc: TestData.Now.AddDays(1), position: 2);
        var completed = TestData.Task(OwnerId, ListId, title: "Done", isCompleted: true, position: 3);
        var handler = Handler(important, planned, completed);

        Assert.Equal([important.Id.ToString()], (await handler.Handle(Query(view: "important"), CancellationToken.None)).Select(t => t.Id));
        Assert.Equal([planned.Id.ToString()], (await handler.Handle(Query(view: "planned"), CancellationToken.None)).Select(t => t.Id));
        Assert.Equal([completed.Id.ToString()], (await handler.Handle(Query(view: "completed"), CancellationToken.None)).Select(t => t.Id));
        Assert.Equal(3, (await handler.Handle(Query(view: "all"), CancellationToken.None)).Count);
    }

    [Fact]
    public async Task Handle_Search_MatchesTitleAndNotesCaseInsensitively()
    {
        // Arrange
        var byTitle = TestData.Task(OwnerId, ListId, title: "Buy MILK", notes: "none", position: 1);
        var byNotes = TestData.Task(OwnerId, ListId, title: "Errands", notes: "Remember milk and eggs", position: 2);
        var other = TestData.Task(OwnerId, ListId, title: "Clean", notes: "Bathroom", position: 3);

        // Act
        var result = await Handler(byTitle, byNotes, other).Handle(Query(search: "  mIlK  "), CancellationToken.None);

        // Assert
        Assert.Equal([byTitle.Id.ToString(), byNotes.Id.ToString()], result.Select(t => t.Id));
    }

    [Theory]
    [InlineData("50%", "50% off", "500 off")]
    [InlineData("a_b", "a_b literal", "axb")]
    [InlineData("[tag]", "[tag] text", "tag text")]
    [InlineData(@"c:\", @"c:\file", "c:file")]
    public async Task Handle_Search_TreatsWildcardCharactersLiterally(string term, string matching, string nonMatching)
    {
        var hit = TestData.Task(OwnerId, ListId, title: matching, position: 1);
        var miss = TestData.Task(OwnerId, ListId, title: nonMatching, position: 2);

        var result = await Handler(hit, miss).Handle(Query(search: term), CancellationToken.None);

        Assert.Equal([hit.Id.ToString()], result.Select(t => t.Id));
    }

    [Fact]
    public async Task Handle_WhitespaceSearch_DoesNotFilter()
    {
        var first = TestData.Task(OwnerId, ListId, title: "First", position: 1);
        var second = TestData.Task(OwnerId, ListId, title: "Second", position: 2);

        var result = await Handler(first, second).Handle(Query(search: "   "), CancellationToken.None);

        Assert.Equal(2, result.Count);
    }

    [Theory]
    [InlineData("title", "Alpha", "beta", "Gamma")]
    [InlineData("alphabetical", "Alpha", "beta", "Gamma")]
    public async Task Handle_TitleSort_IsCaseInsensitive(string sort, string first, string second, string third)
    {
        var c = TestData.Task(OwnerId, ListId, title: third, position: 1);
        var a = TestData.Task(OwnerId, ListId, title: first, position: 2);
        var b = TestData.Task(OwnerId, ListId, title: second, position: 3);

        var result = await Handler(c, b, a).Handle(Query(sort: sort), CancellationToken.None);

        Assert.Equal([a.Id.ToString(), b.Id.ToString(), c.Id.ToString()], result.Select(t => t.Id));
    }

    [Theory]
    [InlineData("due")]
    [InlineData("duedate")]
    public async Task Handle_DueSort_PutsTasksWithoutDueDateLast(string sort)
    {
        var noDue = TestData.Task(OwnerId, ListId, title: "No due", position: 0);
        var later = TestData.Task(OwnerId, ListId, title: "Later", dueAtUtc: TestData.Now.AddDays(2), position: 1);
        var sooner = TestData.Task(OwnerId, ListId, title: "Sooner", dueAtUtc: TestData.Now.AddDays(1), position: 2);

        var result = await Handler(noDue, later, sooner).Handle(Query(sort: sort), CancellationToken.None);

        Assert.Equal([sooner.Id.ToString(), later.Id.ToString(), noDue.Id.ToString()], result.Select(t => t.Id));
    }

    [Fact]
    public async Task Handle_CreatedUpdatedImportanceAndDefaultSorts()
    {
        var older = TestData.Task(OwnerId, ListId, title: "Older", createdAtUtc: TestData.Now.AddDays(-2),
            updatedAtUtc: TestData.Now.AddDays(-1), position: 1);
        var newer = TestData.Task(OwnerId, ListId, title: "Newer", createdAtUtc: TestData.Now.AddDays(-1),
            updatedAtUtc: TestData.Now.AddDays(-2), isImportant: true, position: 2);
        var handler = Handler(older, newer);

        Assert.Equal([older.Id.ToString(), newer.Id.ToString()],
            (await handler.Handle(Query(sort: "created"), CancellationToken.None)).Select(t => t.Id));
        Assert.Equal([newer.Id.ToString(), older.Id.ToString()],
            (await handler.Handle(Query(sort: "updated"), CancellationToken.None)).Select(t => t.Id));
        Assert.Equal([newer.Id.ToString(), older.Id.ToString()],
            (await handler.Handle(Query(sort: "importance"), CancellationToken.None)).Select(t => t.Id));
        Assert.Equal([older.Id.ToString(), newer.Id.ToString()],
            (await handler.Handle(Query(), CancellationToken.None)).Select(t => t.Id));
    }
}
