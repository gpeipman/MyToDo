namespace MyToDo.Application.Dtos;

public sealed record CreateSubtaskRequest(string Title, bool? IsCompleted, double? Position);
