namespace MyToDo.Application.Dtos;

public sealed record UserProfile(string Id, string Email, string DisplayName, DateTime LastAuthenticatedUtc);

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, UserProfile Profile);
