using MyToDo.Application.Common;
using MyToDo.Application.Tasks;
using MyToDo.UnitTests.TestSupport;
using Moq;
using Xunit;

namespace MyToDo.UnitTests.Tasks;

public sealed class CreateTaskHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();

    [Fact]
    public async Task Handle_Unauthenticated_ThrowsUnauthorized()
    {
        var handler = new CreateTaskHandler(TestDb.Create().Object, new FakeCurrentUser(OwnerId, false));

        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new CreateTaskCommand(TestData.CreateTask()), CancellationToken.None));
        Assert.Equal(401, error.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_BlankTitle_ThrowsBadRequest_AndDoesNotSave(string title)
    {
        var list = TestData.List(OwnerId);
        var db = TestDb.Create(lists: [list]);
        var handler = new CreateTaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new CreateTaskCommand(TestData.CreateTask(list.Id.ToString(), title)), CancellationToken.None));
        Assert.Empty(db.Object.Tasks);
        db.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_NoListId_UsesDefaultList_AndAppliesDefaults()
    {
        // Arrange
        var deleted = TestData.List(OwnerId, isDefault: true, createdAtUtc: TestData.Now.AddDays(-3), deletedAtUtc: TestData.Now);
        var earlier = TestData.List(OwnerId, name: "Earlier", isDefault: false, createdAtUtc: TestData.Now.AddDays(-2));
        var preferred = TestData.List(OwnerId, name: "Preferred", isDefault: true, createdAtUtc: TestData.Now.AddDays(-1));
        var db = TestDb.Create(lists: [deleted, earlier, preferred]);
        var handler = new CreateTaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act
        var payload = await handler.Handle(
            new CreateTaskCommand(TestData.CreateTask(title: "  Buy milk  ")), CancellationToken.None);

        // Assert
        var task = Assert.Single(db.Object.Tasks);
        Assert.Equal(preferred.Id, task.ListId);
        Assert.Equal(OwnerId, task.OwnerId);
        Assert.Equal("Buy milk", task.Title);
        Assert.Equal(string.Empty, task.Notes);
        Assert.False(task.IsCompleted);
        Assert.False(task.IsImportant);
        Assert.False(task.MyDay);
        Assert.Equal(0, task.Position);
        Assert.Null(task.CompletedAtUtc);
        Assert.Equal(task.Id.ToString(), payload.Id);
        db.VerifySaved(Times.Once());
    }

    [Fact]
    public async Task Handle_ExplicitListId_UsesOwnActiveList_AndKeepsProvidedFields()
    {
        // Arrange
        var defaultList = TestData.List(OwnerId, isDefault: true);
        var target = TestData.List(OwnerId, name: "Work", isDefault: false);
        var due = TestData.Now.AddDays(2);
        var db = TestDb.Create(lists: [defaultList, target]);
        var handler = new CreateTaskHandler(db.Object, new FakeCurrentUser(OwnerId));
        var request = TestData.CreateTask(target.Id.ToString(), "Report", "Quarterly", due, isImportant: true, myDay: true, position: 3.5);

        // Act
        var payload = await handler.Handle(new CreateTaskCommand(request), CancellationToken.None);

        // Assert
        var task = Assert.Single(db.Object.Tasks);
        Assert.Equal(target.Id, task.ListId);
        Assert.Equal("Quarterly", task.Notes);
        Assert.Equal(due, task.DueAtUtc);
        Assert.True(task.IsImportant);
        Assert.True(task.MyDay);
        Assert.Equal(3.5, task.Position);
        Assert.Equal(target.Id.ToString(), payload.ListId);
        db.VerifySaved(Times.Once());
    }

    [Theory]
    [InlineData("foreign")]
    [InlineData("deleted")]
    public async Task Handle_UnavailableList_ThrowsBadRequest(string kind)
    {
        // Arrange
        var ownDefault = TestData.List(OwnerId, isDefault: true);
        var target = kind == "foreign"
            ? TestData.List(Guid.NewGuid())
            : TestData.List(OwnerId, isDefault: false, deletedAtUtc: TestData.Now);
        var db = TestDb.Create(lists: [ownDefault, target]);
        var handler = new CreateTaskHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new CreateTaskCommand(TestData.CreateTask(target.Id.ToString())), CancellationToken.None));
        Assert.Empty(db.Object.Tasks);
        db.VerifySaved(Times.Never());
    }
}
