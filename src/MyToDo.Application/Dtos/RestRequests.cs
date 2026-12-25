namespace MyToDo.Application.Dtos;

public sealed record RegisterRequest(string Email, string Password, string? DisplayName);
public sealed record LoginRequest(string Email, string Password);

public sealed record CreateListRequest(string Name, bool? IsDefault);
public sealed record UpdateListRequest(string Name, bool? IsDefault);

public sealed record CreateTaskRequest(
    string ListId,
    string Title,
    string? Notes,
    DateTime? DueAtUtc,
    DateTime? ReminderAtUtc,
    bool? IsImportant,
    bool? MyDay,
    double? Position);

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

public sealed record MoveTaskRequest(string ListId);

public sealed record CreateSubtaskRequest(string Title, bool? IsCompleted, double? Position);
public sealed record UpdateSubtaskRequest(string Title, bool? IsCompleted, double? Position);
