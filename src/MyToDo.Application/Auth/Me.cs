using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Auth;

public sealed record MeQuery : IRequest<UserProfile>;

public sealed class MeHandler(IAppDbContext db, ICurrentUserService currentUser) : IRequestHandler<MeQuery, UserProfile>
{
    public async Task<UserProfile> Handle(MeQuery request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == currentUser.UserId, cancellationToken)
                   ?? throw new NotFoundException("User not found.");
        return RegisterHandler.Profile(user);
    }
}
