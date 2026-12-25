using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Tasks;

public sealed record DeleteTaskCommand(Guid Id) : IRequest<TaskPayload>;

public sealed class DeleteTaskHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<DeleteTaskCommand, TaskPayload>
{
    public async Task<TaskPayload> Handle(DeleteTaskCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();
        var task = await db.Tasks.FirstOrDefaultAsync(
            t => t.Id == request.Id && t.OwnerId == currentUser.UserId, cancellationToken)
            ?? throw new NotFoundException("Task not found.");

        if (task.DeletedAtUtc is null)
        {
            task.DeletedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }
        return PayloadMapper.ToPayload(task);
    }
}
