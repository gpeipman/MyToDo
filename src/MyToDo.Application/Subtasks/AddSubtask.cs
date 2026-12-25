using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;
using MyToDo.Domain.Entities;

namespace MyToDo.Application.Subtasks;

public sealed record AddSubtaskCommand(Guid TaskId, CreateSubtaskRequest Request) : IRequest<SubtaskPayload>;

public sealed class AddSubtaskHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<AddSubtaskCommand, SubtaskPayload>
{
    public async Task<SubtaskPayload> Handle(AddSubtaskCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();
        var task = await EntityLookup.FindTask(db, currentUser.UserId, request.TaskId, cancellationToken);
        if (task is null || task.DeletedAtUtc is not null) throw new NotFoundException("Task not found.");

        var title = (request.Request.Title ?? string.Empty).Trim();
        if (title.Length == 0) throw new BadRequestException("A subtask title is required.");

        var subtask = new Subtask
        {
            Id = Guid.NewGuid(),
            OwnerId = currentUser.UserId,
            TaskId = task.Id,
            Title = title,
            IsCompleted = request.Request.IsCompleted ?? false,
            Position = request.Request.Position ?? 0,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.Subtasks.Add(subtask);
        await db.SaveChangesAsync(cancellationToken);
        return PayloadMapper.ToPayload(subtask);
    }
}
