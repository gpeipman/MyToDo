using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Tasks;

public sealed record CompleteTaskCommand(Guid Id) : IRequest<TaskPayload>;

public sealed class CompleteTaskHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<CompleteTaskCommand, TaskPayload>
{
    public async Task<TaskPayload> Handle(CompleteTaskCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();
        var task = await db.Tasks.FirstOrDefaultAsync(
            t => t.Id == request.Id && t.OwnerId == currentUser.UserId && t.DeletedAtUtc == null,
            cancellationToken) ?? throw new NotFoundException("Task not found.");

        task.IsCompleted = true;
        task.CompletedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return PayloadMapper.ToPayload(task);
    }
}
