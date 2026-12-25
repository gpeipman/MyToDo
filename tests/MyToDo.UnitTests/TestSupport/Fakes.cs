using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Domain.Entities;

namespace MyToDo.UnitTests.TestSupport;

internal sealed class FakeCurrentUser(Guid userId, bool isAuthenticated = true) : ICurrentUserService
{
    public bool IsAuthenticated => isAuthenticated;
    public Guid UserId => isAuthenticated ? userId : throw new UnauthorizedAppException();
}

internal sealed class FakePasswordHasher : IPasswordHasher
{
    public int VerifyCalls { get; private set; }
    public string LastPassword { get; private set; } = string.Empty;
    public bool VerifyResult { get; set; } = true;
    public bool NeedsRehashResult { get; set; }
    public int HashCalls { get; private set; }
    public string LastHashedPassword { get; private set; } = string.Empty;
    public string HashToReturn { get; set; } = "new-hash";
    public string SaltToReturn { get; set; } = "new-salt";

    public (string Hash, string Salt) Hash(string password)
    {
        HashCalls++;
        LastHashedPassword = password;
        return (HashToReturn, SaltToReturn);
    }

    public bool Verify(string password, string hash, string salt)
    {
        VerifyCalls++;
        LastPassword = password;
        return VerifyResult;
    }

    public bool NeedsRehash(string hash) => NeedsRehashResult;
}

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
