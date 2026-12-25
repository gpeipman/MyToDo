using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Lists;

public sealed record GetListsQuery : IRequest<IReadOnlyList<ListPayload>>;

public sealed class GetListsHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<GetListsQuery, IReadOnlyList<ListPayload>>
{
    public async Task<IReadOnlyList<ListPayload>> Handle(GetListsQuery request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();
        var lists = await db.TaskLists.AsNoTracking()
            .Where(l => l.OwnerId == currentUser.UserId && l.DeletedAtUtc == null)
            .OrderBy(l => l.Name)
            .ToListAsync(cancellationToken);
        return lists.Select(PayloadMapper.ToPayload).ToList();
    }
}
