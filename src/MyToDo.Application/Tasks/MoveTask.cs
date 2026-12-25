using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Tasks;

public sealed record MoveTaskCommand(Guid Id, MoveTaskRequest Request) : IRequest<TaskPayload>;

public sealed class MoveTaskHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<MoveTaskCommand, TaskPayload>
{
    public async Task<TaskPayload> Handle(MoveTaskCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();
        var task = await db.Tasks.FirstOrDefaultAsync(
            t => t.Id == request.Id && t.OwnerId == currentUser.UserId && t.DeletedAtUtc == null,
            cancellationToken) ?? throw new NotFoundException("Task not found.");

        if (!Guid.TryParse(request.Request.ListId, out var listId)) throw new BadRequestException("Invalid listId.");
        var list = await EntityLookup.FindList(db, currentUser.UserId, listId, cancellationToken);
        if (list is null || list.DeletedAtUtc is not null) throw new BadRequestException("List not found.");

        task.ListId = list.Id;
        await db.SaveChangesAsync(cancellationToken);
        return PayloadMapper.ToPayload(task);
    }
}
