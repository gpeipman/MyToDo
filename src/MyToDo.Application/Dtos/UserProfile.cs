namespace MyToDo.Application.Dtos;

public sealed record UserProfile(string Id, string Email, string DisplayName, DateTime LastAuthenticatedUtc);
