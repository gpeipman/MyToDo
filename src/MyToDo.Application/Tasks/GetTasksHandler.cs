using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using SimpleCQRS;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Tasks;

public sealed class GetTasksHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<GetTasksQuery, IReadOnlyList<TaskPayload>>
{
    public async Task<IReadOnlyList<TaskPayload>> Handle(GetTasksQuery request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();

        Guid? listId = null;
        if (!string.IsNullOrWhiteSpace(request.ListId))
        {
            if (!Guid.TryParse(request.ListId, out var parsed)) throw new BadRequestException("Invalid listId.");
            listId = parsed;
        }

        // Ownership and every filter run in the database, so only matching rows are loaded.
        var query = db.Tasks.AsNoTracking()
            .Where(t => t.OwnerId == currentUser.UserId);

        // For delta sync return changed records (including soft-deleted) without view/search filtering.
        // For normal reads keep existing behavior and hide deleted records.
        if (request.ChangedSinceUtc.HasValue)
        {
            var sinceUtc = DateTime.SpecifyKind(request.ChangedSinceUtc.Value, DateTimeKind.Utc);
            query = query.Where(t => t.UpdatedAtUtc >= sinceUtc);
        }
        else
        {
            query = query.Where(t => t.DeletedAtUtc == null);

            if (listId.HasValue) query = query.Where(t => t.ListId == listId.Value);

            query = request.View?.ToLowerInvariant() switch
            {
                "my-day" or "myday" => query.Where(t => t.MyDay),
                "important" => query.Where(t => t.IsImportant),
                "planned" => query.Where(t => t.DueAtUtc != null),
                "completed" => query.Where(t => t.IsCompleted),
                "all" or null or "" => query,
                _ => throw new BadRequestException("Unknown task view.")
            };

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim();
                query = query.Where(t =>
                    t.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    t.Notes.Contains(term, StringComparison.OrdinalIgnoreCase));
            }
        }

        var tasks = await query.ToListAsync(cancellationToken);

        // Sorting stays in memory to keep one exact ordering across database providers.
        var sorted = request.Sort?.ToLowerInvariant() switch
        {
            "title" or "alphabetical" => tasks.OrderBy(t => t.Title, StringComparer.OrdinalIgnoreCase),
            "due" or "duedate" => tasks.OrderBy(t => t.DueAtUtc.HasValue ? 0 : 1).ThenBy(t => t.DueAtUtc),
            "created" => tasks.OrderBy(t => t.CreatedAtUtc),
            "updated" => tasks.OrderBy(t => t.UpdatedAtUtc),
            "importance" => tasks.OrderByDescending(t => t.IsImportant).ThenBy(t => t.Position),
            _ => tasks.OrderBy(t => t.Position).ThenBy(t => t.CreatedAtUtc)
        };

        return sorted.Select(PayloadMapper.ToPayload).ToList();
    }
}
