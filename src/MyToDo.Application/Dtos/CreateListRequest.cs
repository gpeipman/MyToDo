namespace MyToDo.Application.Dtos;

public sealed record CreateListRequest(string Name, bool? IsDefault);
