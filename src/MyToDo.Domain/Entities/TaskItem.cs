namespace MyToDo.Domain.Entities;

public sealed class TaskItem : IChangeTrackable
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public Guid ListId { get; set; }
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

    public User Owner { get; set; } = null!;
    public TaskList List { get; set; } = null!;
    public ICollection<Subtask> Subtasks { get; set; } = new List<Subtask>();
}
