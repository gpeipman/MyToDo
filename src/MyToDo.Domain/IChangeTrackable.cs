namespace MyToDo.Domain;

public interface IChangeTrackable
{
    Guid Id { get; set; }
    Guid OwnerId { get; set; }
    DateTime UpdatedAtUtc { get; set; }
    DateTime? DeletedAtUtc { get; set; }
}
