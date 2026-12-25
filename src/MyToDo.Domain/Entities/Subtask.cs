namespace MyToDo.Domain.Entities;

public sealed class Subtask : IChangeTrackable
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public Guid TaskId { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public double Position { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    public User Owner { get; set; } = null!;
    public TaskItem Task { get; set; } = null!;
}
