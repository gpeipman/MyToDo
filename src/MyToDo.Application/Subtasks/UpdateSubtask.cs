using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Subtasks;

public sealed record UpdateSubtaskCommand(Guid TaskId, Guid StepId, UpdateSubtaskRequest Request) : IRequest<SubtaskPayload>;

public sealed class UpdateSubtaskHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<UpdateSubtaskCommand, SubtaskPayload>
{
    public async Task<SubtaskPayload> Handle(UpdateSubtaskCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();
        var subtask = await db.Subtasks.FirstOrDefaultAsync(
            s => s.Id == request.StepId && s.TaskId == request.TaskId &&
                 s.OwnerId == currentUser.UserId && s.DeletedAtUtc == null,
            cancellationToken) ?? throw new NotFoundException("Subtask not found.");

        var title = (request.Request.Title ?? string.Empty).Trim();
        if (title.Length == 0) throw new BadRequestException("A subtask title is required.");

        subtask.Title = title;
        subtask.IsCompleted = request.Request.IsCompleted ?? subtask.IsCompleted;
        subtask.Position = request.Request.Position ?? subtask.Position;
        await db.SaveChangesAsync(cancellationToken);
        return PayloadMapper.ToPayload(subtask);
    }
}
