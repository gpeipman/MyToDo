using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using SimpleCQRS;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Subtasks;

public sealed class GetSubtasksHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<GetSubtasksQuery, IReadOnlyList<SubtaskPayload>>
{
    public async Task<IReadOnlyList<SubtaskPayload>> Handle(GetSubtasksQuery request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();

        var query = db.Subtasks.AsNoTracking()
            .Where(s => s.OwnerId == currentUser.UserId);

        if (request.ChangedSinceUtc.HasValue)
        {
            var sinceUtc = DateTime.SpecifyKind(request.ChangedSinceUtc.Value, DateTimeKind.Utc);
            query = query.Where(s => s.UpdatedAtUtc >= sinceUtc);
        }
        else
        {
            query = query.Where(s => s.DeletedAtUtc == null);
        }

        var subtasks = await query
            .OrderBy(s => s.Position)
            .ThenBy(s => s.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return subtasks.Select(PayloadMapper.ToPayload).ToList();
    }
}
