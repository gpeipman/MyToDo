namespace MyToDo.Application.Dtos;

public sealed record CreateTaskRequest(
    string ListId,
    string Title,
    string? Notes,
    DateTime? DueAtUtc,
    DateTime? ReminderAtUtc,
    bool? IsImportant,
    bool? MyDay,
    double? Position);
