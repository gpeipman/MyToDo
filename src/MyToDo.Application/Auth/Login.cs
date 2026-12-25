using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Auth;

public sealed record LoginCommand(LoginRequest Request) : IRequest<AuthResponse>;

public sealed class LoginHandler(IAppDbContext db, IPasswordHasher hasher, ITokenService tokens)
    : IRequestHandler<LoginCommand, AuthResponse>
{
    private static readonly Lock DummyLock = new();
    private static (string Hash, string Salt)? _dummyCredentials;

    public async Task<AuthResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var email = (request.Request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        var password = request.Request.Password ?? string.Empty;

        // Always run one PBKDF2 verification, even for an unknown email, so the response
        // time does not reveal whether the account exists.
        var (hash, salt) = user is null ? DummyCredentials() : (user.PasswordHash, user.PasswordSalt);
        var passwordMatches = hasher.Verify(password, hash, salt);
        if (user is null || !passwordMatches)
            throw new UnauthorizedAppException("Invalid email or password.");

        // Upgrade hashes created with an older iteration count after a successful sign-in.
        if (hasher.NeedsRehash(user.PasswordHash))
        {
            var (newHash, newSalt) = hasher.Hash(password);
            user.PasswordHash = newHash;
            user.PasswordSalt = newSalt;
        }

        user.LastAuthenticatedUtc = DateTime.UtcNow;
        user.UpdatedAtUtc = user.LastAuthenticatedUtc.Value;
        await db.SaveChangesAsync(cancellationToken);

        var token = tokens.Issue(user);
        return new AuthResponse(token.AccessToken, token.ExpiresAtUtc, RegisterHandler.Profile(user));
    }

    /// <summary>A throwaway hash/salt used to spend the same time when no user matches.</summary>
    private (string Hash, string Salt) DummyCredentials()
    {
        if (_dummyCredentials is { } cached) return cached;
        lock (DummyLock)
        {
            return _dummyCredentials ??= hasher.Hash(Guid.NewGuid().ToString("N"));
        }
    }
}
