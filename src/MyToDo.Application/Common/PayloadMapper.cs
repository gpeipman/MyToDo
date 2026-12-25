using MyToDo.Application.Dtos;
using MyToDo.Domain.Entities;

namespace MyToDo.Application.Common;

public static class PayloadMapper
{
    public static ListPayload ToPayload(TaskList l) => new()
    {
        Id = l.Id.ToString(),
        Name = l.Name,
        IsDefault = l.IsDefault,
        CreatedAtUtc = AsUtc(l.CreatedAtUtc),
        UpdatedAtUtc = AsUtc(l.UpdatedAtUtc),
        DeletedAtUtc = AsUtc(l.DeletedAtUtc)
    };

    public static TaskPayload ToPayload(TaskItem t) => new()
    {
        Id = t.Id.ToString(),
        ListId = t.ListId.ToString(),
        Title = t.Title,
        Notes = t.Notes,
        DueAtUtc = AsUtc(t.DueAtUtc),
        ReminderAtUtc = AsUtc(t.ReminderAtUtc),
        IsImportant = t.IsImportant,
        IsCompleted = t.IsCompleted,
        CompletedAtUtc = AsUtc(t.CompletedAtUtc),
        MyDay = t.MyDay,
        Position = t.Position,
        CreatedAtUtc = AsUtc(t.CreatedAtUtc),
        UpdatedAtUtc = AsUtc(t.UpdatedAtUtc),
        DeletedAtUtc = AsUtc(t.DeletedAtUtc)
    };

    public static SubtaskPayload ToPayload(Subtask s) => new()
    {
        Id = s.Id.ToString(),
        TaskId = s.TaskId.ToString(),
        Title = s.Title,
        IsCompleted = s.IsCompleted,
        Position = s.Position,
        CreatedAtUtc = AsUtc(s.CreatedAtUtc),
        UpdatedAtUtc = AsUtc(s.UpdatedAtUtc),
        DeletedAtUtc = AsUtc(s.DeletedAtUtc)
    };

    public static object ToPayload(object entity) => entity switch
    {
        TaskList list => ToPayload(list),
        TaskItem task => ToPayload(task),
        Subtask subtask => ToPayload(subtask),
        _ => throw new ArgumentException($"Unsupported entity type: {entity.GetType().Name}", nameof(entity))
    };

    public static DateTime AsUtc(DateTime value) => value.Kind == DateTimeKind.Utc
        ? value
        : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    public static DateTime? AsUtc(DateTime? value) => value.HasValue ? AsUtc(value.Value) : null;
}
