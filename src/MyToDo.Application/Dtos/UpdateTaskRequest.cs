namespace MyToDo.Application.Dtos;

public sealed record UpdateTaskRequest(
    string? ListId,
    string Title,
    string? Notes,
    DateTime? DueAtUtc,
    DateTime? ReminderAtUtc,
    bool? IsImportant,
    bool? IsCompleted,
    bool? MyDay,
    double? Position);
