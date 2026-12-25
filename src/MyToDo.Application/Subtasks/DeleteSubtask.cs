using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Subtasks;

public sealed record DeleteSubtaskCommand(Guid TaskId, Guid StepId) : IRequest<SubtaskPayload>;

public sealed class DeleteSubtaskHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<DeleteSubtaskCommand, SubtaskPayload>
{
    public async Task<SubtaskPayload> Handle(DeleteSubtaskCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();
        var subtask = await db.Subtasks.FirstOrDefaultAsync(
            s => s.Id == request.StepId && s.TaskId == request.TaskId && s.OwnerId == currentUser.UserId,
            cancellationToken) ?? throw new NotFoundException("Subtask not found.");

        if (subtask.DeletedAtUtc is null)
        {
            subtask.DeletedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }
        return PayloadMapper.ToPayload(subtask);
    }
}
