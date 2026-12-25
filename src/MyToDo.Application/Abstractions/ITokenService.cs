using MyToDo.Domain.Entities;

namespace MyToDo.Application.Abstractions;

public sealed record IssuedToken(string AccessToken, DateTime ExpiresAtUtc);

public interface ITokenService
{
    IssuedToken Issue(User user);
}
