using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Domain.Entities;

namespace MyToDo.Application.Common;

public static class EntityLookup
{
    public static async Task<TaskList?> FindList(IAppDbContext db, Guid ownerId, Guid id, CancellationToken ct) =>
        await db.TaskLists.FirstOrDefaultAsync(l => l.Id == id && l.OwnerId == ownerId, ct);

    public static async Task<TaskList?> DefaultList(IAppDbContext db, Guid ownerId, CancellationToken ct) =>
        await db.TaskLists
            .Where(l => l.OwnerId == ownerId && l.DeletedAtUtc == null && l.IsDefault)
            .OrderBy(l => l.CreatedAtUtc)
            .FirstOrDefaultAsync(ct)
        ?? await db.TaskLists
            .Where(l => l.OwnerId == ownerId && l.DeletedAtUtc == null)
            .OrderBy(l => l.CreatedAtUtc)
            .FirstOrDefaultAsync(ct);

    public static async Task<TaskItem?> FindTask(IAppDbContext db, Guid ownerId, Guid id, CancellationToken ct) =>
        await db.Tasks.FirstOrDefaultAsync(t => t.Id == id && t.OwnerId == ownerId, ct);
}
