using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Domain.Entities;

namespace MyToDo.UnitTests.TestSupport;

internal sealed class FakeCurrentUser(Guid userId, bool isAuthenticated = true) : ICurrentUserService
{
    public bool IsAuthenticated => isAuthenticated;
    public Guid UserId => isAuthenticated ? userId : throw new UnauthorizedAppException();
}
