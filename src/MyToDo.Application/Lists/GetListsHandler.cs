using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using SimpleCQRS;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Lists;

public sealed class GetListsHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<GetListsQuery, IReadOnlyList<ListPayload>>
{
    public async Task<IReadOnlyList<ListPayload>> Handle(GetListsQuery request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();

        var query = db.TaskLists.AsNoTracking()
            .Where(l => l.OwnerId == currentUser.UserId);

        if (request.ChangedSinceUtc.HasValue)
        {
            var sinceUtc = DateTime.SpecifyKind(request.ChangedSinceUtc.Value, DateTimeKind.Utc);
            query = query.Where(l => l.UpdatedAtUtc >= sinceUtc);
        }
        else
        {
            query = query.Where(l => l.DeletedAtUtc == null);
        }

        var lists = await query
            .OrderBy(l => l.Name)
            .ToListAsync(cancellationToken);
        return lists.Select(PayloadMapper.ToPayload).ToList();
    }
}
