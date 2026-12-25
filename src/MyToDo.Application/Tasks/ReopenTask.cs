using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Tasks;

public sealed record ReopenTaskCommand(Guid Id) : IRequest<TaskPayload>;

public sealed class ReopenTaskHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<ReopenTaskCommand, TaskPayload>
{
    public async Task<TaskPayload> Handle(ReopenTaskCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();
        var task = await db.Tasks.FirstOrDefaultAsync(
            t => t.Id == request.Id && t.OwnerId == currentUser.UserId && t.DeletedAtUtc == null,
            cancellationToken) ?? throw new NotFoundException("Task not found.");

        task.IsCompleted = false;
        task.CompletedAtUtc = null;
        await db.SaveChangesAsync(cancellationToken);
        return PayloadMapper.ToPayload(task);
    }
}
