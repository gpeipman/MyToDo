using MyToDo.Application.Common;
using MyToDo.Application.Lists;
using MyToDo.UnitTests.TestSupport;
using Xunit;

namespace MyToDo.UnitTests.Lists;

public sealed class GetListsHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();

    [Fact]
    public async Task Handle_Unauthenticated_ThrowsUnauthorized()
    {
        var handler = new GetListsHandler(TestDb.Create().Object, new FakeCurrentUser(OwnerId, false));

        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            handler.Handle(new GetListsQuery(), CancellationToken.None));
        Assert.Equal(401, error.StatusCode);
    }

    [Fact]
    public async Task Handle_ReturnsOnlyOwnActiveLists_OrderedByName()
    {
        // Arrange
        var ownZ = TestData.List(OwnerId, name: "Zebra");
        var ownA = TestData.List(OwnerId, name: "Apples");
        var ownDeleted = TestData.List(OwnerId, name: "AAA", deletedAtUtc: TestData.Now);
        var foreign = TestData.List(Guid.NewGuid(), name: "BBB");
        var db = TestDb.Create(lists: [ownZ, ownDeleted, foreign, ownA]);
        var handler = new GetListsHandler(db.Object, new FakeCurrentUser(OwnerId));

        // Act
        var result = await handler.Handle(new GetListsQuery(), CancellationToken.None);

        // Assert
        Assert.Equal([ownA.Id.ToString(), ownZ.Id.ToString()], result.Select(l => l.Id));
    }
}
