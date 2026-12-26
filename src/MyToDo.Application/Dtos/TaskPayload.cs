namespace MyToDo.Application.Dtos;

public sealed class TaskPayload
{
    public string Id { get; set; } = string.Empty;
    public string ListId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateTime? DueAtUtc { get; set; }
    public DateTime? ReminderAtUtc { get; set; }
    public bool IsImportant { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public bool MyDay { get; set; }
    public double Position { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
}
