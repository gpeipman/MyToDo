using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;
using MyToDo.Domain.Entities;

namespace MyToDo.Application.Auth;

public sealed record RegisterCommand(RegisterRequest Request) : IRequest<AuthResponse>;

public sealed class RegisterHandler(
    IAppDbContext db,
    IPasswordHasher hasher,
    ITokenService tokens) : IRequestHandler<RegisterCommand, AuthResponse>
{
    public async Task<AuthResponse> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var email = (request.Request.Email ?? string.Empty).Trim().ToLowerInvariant();

        // Email format, lengths and the password policy are enforced by RegisterCommandValidator
        // before this handler runs; only normalization and uniqueness remain here.
        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
            throw new BadRequestException("An account with this email already exists.");

        var now = DateTime.UtcNow;
        var (hash, salt) = hasher.Hash(request.Request.Password);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            DisplayName = string.IsNullOrWhiteSpace(request.Request.DisplayName)
                ? email.Split('@')[0]
                : request.Request.DisplayName.Trim(),
            PasswordHash = hash,
            PasswordSalt = salt,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            LastAuthenticatedUtc = now
        };
        db.Users.Add(user);

        var defaultList = new TaskList
        {
            Id = Guid.NewGuid(),
            OwnerId = user.Id,
            Name = "Tasks",
            IsDefault = true,
            CreatedAtUtc = now
        };
        db.TaskLists.Add(defaultList);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.Entries.Any(e => e.Entity is User))
        {
            // Two concurrent registrations can both pass the check above; the unique
            // email index then rejects the second one. Report it as a normal duplicate.
            throw new BadRequestException("An account with this email already exists.");
        }

        var token = tokens.Issue(user);
        return new AuthResponse(token.AccessToken, token.ExpiresAtUtc, Profile(user));
    }

    internal static UserProfile Profile(User user) =>
        new(user.Id.ToString(), user.Email, user.DisplayName,
            PayloadMapper.AsUtc(user.LastAuthenticatedUtc ?? user.CreatedAtUtc));
}
