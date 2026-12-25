using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Tasks;

public sealed record UpdateTaskCommand(Guid Id, UpdateTaskRequest Request) : IRequest<TaskPayload>;

public sealed class UpdateTaskHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<UpdateTaskCommand, TaskPayload>
{
    public async Task<TaskPayload> Handle(UpdateTaskCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();
        var task = await db.Tasks.FirstOrDefaultAsync(
            t => t.Id == request.Id && t.OwnerId == currentUser.UserId && t.DeletedAtUtc == null,
            cancellationToken) ?? throw new NotFoundException("Task not found.");

        var title = (request.Request.Title ?? string.Empty).Trim();
        if (title.Length == 0) throw new BadRequestException("A task title is required.");

        if (!string.IsNullOrWhiteSpace(request.Request.ListId) &&
            Guid.TryParse(request.Request.ListId, out var listId) && listId != task.ListId)
        {
            var list = await EntityLookup.FindList(db, currentUser.UserId, listId, cancellationToken);
            if (list is null || list.DeletedAtUtc is not null) throw new BadRequestException("List not found.");
            task.ListId = list.Id;
        }

        task.Title = title;
        task.Notes = request.Request.Notes ?? string.Empty;
        task.DueAtUtc = request.Request.DueAtUtc;
        task.ReminderAtUtc = request.Request.ReminderAtUtc;
        task.IsImportant = request.Request.IsImportant ?? false;
        task.MyDay = request.Request.MyDay ?? false;
        task.Position = request.Request.Position ?? 0;

        // Completion is server-owned state, consistent with CompleteTask/ReopenTask:
        // a completed task always has a timestamp, a reopened one never does.
        task.IsCompleted = request.Request.IsCompleted ?? false;
        if (task.IsCompleted) task.CompletedAtUtc ??= DateTime.UtcNow;
        else task.CompletedAtUtc = null;
        await db.SaveChangesAsync(cancellationToken);
        return PayloadMapper.ToPayload(task);
    }
}
