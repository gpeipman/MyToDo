using MyToDo.Application.Dtos;
using MyToDo.Domain.Entities;

namespace MyToDo.UnitTests.TestSupport;

internal static class TestData
{
    public static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    public static User User(
        Guid? id = null,
        string email = "user@example.com",
        string displayName = "User",
        string passwordHash = "pbkdf2-sha256$1000$AAAA",
        string passwordSalt = "salt") => new()
    {
        Id = id ?? Guid.NewGuid(),
        Email = email,
        DisplayName = displayName,
        PasswordHash = passwordHash,
        PasswordSalt = passwordSalt,
        CreatedAtUtc = Now,
        UpdatedAtUtc = Now
    };

    public static TaskList List(
        Guid ownerId,
        Guid? id = null,
        string name = "Tasks",
        bool isDefault = true,
        DateTime? createdAtUtc = null,
        DateTime? deletedAtUtc = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        OwnerId = ownerId,
        Name = name,
        IsDefault = isDefault,
        CreatedAtUtc = createdAtUtc ?? Now,
        UpdatedAtUtc = createdAtUtc ?? Now,
        DeletedAtUtc = deletedAtUtc
    };

    public static TaskItem Task(
        Guid ownerId,
        Guid listId,
        Guid? id = null,
        string title = "Task",
        string notes = "",
        double position = 0,
        DateTime? createdAtUtc = null,
        DateTime? updatedAtUtc = null,
        DateTime? deletedAtUtc = null,
        DateTime? dueAtUtc = null,
        DateTime? completedAtUtc = null,
        bool isCompleted = false,
        bool isImportant = false,
        bool myDay = false) => new()
    {
        Id = id ?? Guid.NewGuid(),
        OwnerId = ownerId,
        ListId = listId,
        Title = title,
        Notes = notes,
        Position = position,
        CreatedAtUtc = createdAtUtc ?? Now,
        UpdatedAtUtc = updatedAtUtc ?? createdAtUtc ?? Now,
        DeletedAtUtc = deletedAtUtc,
        DueAtUtc = dueAtUtc,
        CompletedAtUtc = completedAtUtc,
        IsCompleted = isCompleted,
        IsImportant = isImportant,
        MyDay = myDay
    };

    public static Subtask Subtask(
        Guid ownerId,
        Guid taskId,
        Guid? id = null,
        string title = "Step",
        bool isCompleted = false,
        double position = 0,
        DateTime? deletedAtUtc = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        OwnerId = ownerId,
        TaskId = taskId,
        Title = title,
        IsCompleted = isCompleted,
        Position = position,
        CreatedAtUtc = Now,
        UpdatedAtUtc = Now,
        DeletedAtUtc = deletedAtUtc
    };

    public static RegisterRequest Register(
        string email = "user@example.com",
        string password = "Passw0rd!23",
        string? displayName = "User") => new(email, password, displayName);

    public static LoginRequest Login(string email = "user@example.com", string password = "Passw0rd!23") =>
        new(email, password);

    public static CreateListRequest CreateList(string name = "Groceries", bool? isDefault = null) =>
        new(name, isDefault);

    public static UpdateListRequest UpdateList(string name = "Groceries", bool? isDefault = null) =>
        new(name, isDefault);

    public static CreateTaskRequest CreateTask(
        string? listId = null,
        string title = "Buy milk",
        string? notes = null,
        DateTime? dueAtUtc = null,
        DateTime? reminderAtUtc = null,
        bool? isImportant = null,
        bool? myDay = null,
        double? position = null) => new(listId ?? string.Empty, title, notes, dueAtUtc, reminderAtUtc, isImportant, myDay, position);

    public static UpdateTaskRequest UpdateTask(
        string? listId = null,
        string title = "Buy milk",
        string? notes = null,
        DateTime? dueAtUtc = null,
        DateTime? reminderAtUtc = null,
        bool? isImportant = null,
        bool? isCompleted = null,
        bool? myDay = null,
        double? position = null) => new(listId, title, notes, dueAtUtc, reminderAtUtc, isImportant, isCompleted, myDay, position);

    public static CreateSubtaskRequest CreateSubtask(string title = "Check fridge", bool? isCompleted = null, double? position = null) =>
        new(title, isCompleted, position);

    public static UpdateSubtaskRequest UpdateSubtask(string title = "Check fridge", bool? isCompleted = null, double? position = null) =>
        new(title, isCompleted, position);
}
