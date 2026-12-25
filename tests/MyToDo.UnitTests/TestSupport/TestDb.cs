using MyToDo.Application.Abstractions;
using MyToDo.Domain.Entities;
using Moq;

namespace MyToDo.UnitTests.TestSupport;

internal static class TestDb
{
    public static Mock<IAppDbContext> Create(
        IEnumerable<User>? users = null,
        IEnumerable<TaskList>? lists = null,
        IEnumerable<TaskItem>? tasks = null,
        IEnumerable<Subtask>? subtasks = null,
        int saveResult = 1)
    {
        var db = new Mock<IAppDbContext>();
        db.SetupGet(x => x.Users).Returns((users ?? []).AsMockDbSet());
        db.SetupGet(x => x.TaskLists).Returns((lists ?? []).AsMockDbSet());
        db.SetupGet(x => x.Tasks).Returns((tasks ?? []).AsMockDbSet());
        db.SetupGet(x => x.Subtasks).Returns((subtasks ?? []).AsMockDbSet());
        db.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(saveResult);
        return db;
    }

    public static void VerifySaved(this Mock<IAppDbContext> db, Times times) =>
        db.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), times);
}
