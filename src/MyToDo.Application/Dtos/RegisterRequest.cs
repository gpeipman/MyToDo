namespace MyToDo.Application.Dtos;

public sealed record RegisterRequest(string Email, string Password, string? DisplayName);
