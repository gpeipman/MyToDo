namespace MyToDo.Application.Dtos;

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, UserProfile Profile);
