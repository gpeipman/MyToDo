using MyToDo.Domain.Entities;

namespace MyToDo.Application.Abstractions;

public interface ITokenService
{
    IssuedToken Issue(User user);
}
