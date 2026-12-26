namespace MyToDo.Application.Dtos;

public sealed record UpdateListRequest(string Name, bool? IsDefault);
