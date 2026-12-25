using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;
using MyToDo.Domain.Entities;

namespace MyToDo.Application.Tasks;

public sealed record CreateTaskCommand(CreateTaskRequest Request) : IRequest<TaskPayload>;

public sealed class CreateTaskHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<CreateTaskCommand, TaskPayload>
{
    public async Task<TaskPayload> Handle(CreateTaskCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();
        var title = (request.Request.Title ?? string.Empty).Trim();
        if (title.Length == 0) throw new BadRequestException("A task title is required.");

        var listId = Guid.TryParse(request.Request.ListId, out var parsed) ? parsed : Guid.Empty;
        var list = listId == Guid.Empty
            ? await EntityLookup.DefaultList(db, currentUser.UserId, cancellationToken)
            : await EntityLookup.FindList(db, currentUser.UserId, listId, cancellationToken);
        if (list is null || list.DeletedAtUtc is not null) throw new BadRequestException("List not found.");

        var now = DateTime.UtcNow;
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            OwnerId = currentUser.UserId,
            ListId = list.Id,
            Title = title,
            Notes = request.Request.Notes ?? string.Empty,
            DueAtUtc = request.Request.DueAtUtc,
            ReminderAtUtc = request.Request.ReminderAtUtc,
            IsImportant = request.Request.IsImportant ?? false,
            IsCompleted = false,
            MyDay = request.Request.MyDay ?? false,
            Position = request.Request.Position ?? 0,
            CreatedAtUtc = now
        };
        db.Tasks.Add(task);
        await db.SaveChangesAsync(cancellationToken);
        return PayloadMapper.ToPayload(task);
    }
}
