using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Domain.Entities;

namespace MyToDo.UnitTests.TestSupport;

internal sealed class FakeTokenService : ITokenService
{
    public User? IssuedFor { get; private set; }
    public int IssueCalls { get; private set; }

    public IssuedToken Issue(User user)
    {
        IssueCalls++;
        IssuedFor = user;
        return new IssuedToken("token", DateTime.UtcNow.AddHours(12));
    }
}
