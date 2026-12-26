namespace MyToDo.Application.Dtos;

public sealed record UpdateSubtaskRequest(string Title, bool? IsCompleted, double? Position);
