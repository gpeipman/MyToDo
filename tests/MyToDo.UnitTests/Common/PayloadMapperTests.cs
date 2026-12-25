using MyToDo.Application.Common;
using MyToDo.Application.Dtos;
using MyToDo.Domain.Entities;
using MyToDo.UnitTests.TestSupport;
using Xunit;

namespace MyToDo.UnitTests.Common;

public sealed class PayloadMapperTests
{
    [Fact]
    public void ToPayload_TaskList_MapsAllFields()
    {
        var list = TestData.List(Guid.NewGuid(), name: "Groceries",
            createdAtUtc: TestData.Now, deletedAtUtc: TestData.Now.AddDays(1));

        var payload = PayloadMapper.ToPayload(list);

        Assert.Equal(list.Id.ToString(), payload.Id);
        Assert.Equal("Groceries", payload.Name);
        Assert.Equal(list.IsDefault, payload.IsDefault);
        Assert.Equal(list.CreatedAtUtc, payload.CreatedAtUtc);
        Assert.Equal(list.UpdatedAtUtc, payload.UpdatedAtUtc);
        Assert.Equal(list.DeletedAtUtc, payload.DeletedAtUtc);
    }

    [Fact]
    public void ToPayload_TaskItem_MapsAllFields()
    {
        var ownerId = Guid.NewGuid();
        var listId = Guid.NewGuid();
        var due = TestData.Now.AddDays(1);
        var task = TestData.Task(ownerId, listId, title: "Buy milk", notes: "2%", dueAtUtc: due,
            isImportant: true, myDay: true, position: 4.5, isCompleted: true, completedAtUtc: TestData.Now);

        var payload = PayloadMapper.ToPayload(task);

        Assert.Equal(task.Id.ToString(), payload.Id);
        Assert.Equal(listId.ToString(), payload.ListId);
        Assert.Equal("Buy milk", payload.Title);
        Assert.Equal("2%", payload.Notes);
        Assert.Equal(due, payload.DueAtUtc);
        Assert.Equal(task.IsImportant, payload.IsImportant);
        Assert.Equal(task.MyDay, payload.MyDay);
        Assert.Equal(4.5, payload.Position);
        Assert.True(payload.IsCompleted);
        Assert.Equal(task.CompletedAtUtc, payload.CompletedAtUtc);
    }

    [Fact]
    public void ToPayload_Subtask_MapsAllFields()
    {
        var subtask = TestData.Subtask(Guid.NewGuid(), Guid.NewGuid(), title: "Check fridge", isCompleted: true, position: 2);

        var payload = PayloadMapper.ToPayload(subtask);

        Assert.Equal(subtask.Id.ToString(), payload.Id);
        Assert.Equal(subtask.TaskId.ToString(), payload.TaskId);
        Assert.Equal("Check fridge", payload.Title);
        Assert.True(payload.IsCompleted);
        Assert.Equal(2, payload.Position);
    }

    [Fact]
    public void ToPayload_Object_DispatchesByEntityType()
    {
        var list = TestData.List(Guid.NewGuid());
        var task = TestData.Task(Guid.NewGuid(), list.Id);
        var subtask = TestData.Subtask(Guid.NewGuid(), task.Id);

        Assert.Equal(list.Id.ToString(), Assert.IsType<ListPayload>(PayloadMapper.ToPayload((object)list)).Id);
        Assert.Equal(task.Id.ToString(), Assert.IsType<TaskPayload>(PayloadMapper.ToPayload((object)task)).Id);
        Assert.Equal(subtask.Id.ToString(), Assert.IsType<SubtaskPayload>(PayloadMapper.ToPayload((object)subtask)).Id);
        Assert.Throws<ArgumentException>(() => PayloadMapper.ToPayload((object)TestData.User()));
    }

    [Fact]
    public void AsUtc_ConvertsUnspecifiedKind_AndPreservesNull()
    {
        var unspecified = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var utc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var converted = PayloadMapper.AsUtc(unspecified);

        Assert.Equal(DateTimeKind.Utc, converted.Kind);
        Assert.Equal(utc, converted);
        Assert.Equal(DateTimeKind.Utc, PayloadMapper.AsUtc(utc).Kind);
        Assert.Null(PayloadMapper.AsUtc((DateTime?)null));
    }
}
