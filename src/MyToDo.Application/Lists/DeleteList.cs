using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Lists;

public sealed record DeleteListCommand(Guid Id) : IRequest<ListPayload>;

public sealed class DeleteListHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<DeleteListCommand, ListPayload>
{
    public async Task<ListPayload> Handle(DeleteListCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();
        var list = await db.TaskLists.FirstOrDefaultAsync(
            l => l.Id == request.Id && l.OwnerId == currentUser.UserId, cancellationToken)
            ?? throw new NotFoundException("List not found.");

        if (list.DeletedAtUtc is null)
        {
            var remaining = await db.TaskLists.CountAsync(
                l => l.OwnerId == currentUser.UserId && l.DeletedAtUtc == null && l.Id != list.Id,
                cancellationToken);
            if (remaining == 0)
                throw new BadRequestException("The last list cannot be deleted.");

            var wasDefault = list.IsDefault;
            list.DeletedAtUtc = DateTime.UtcNow;
            list.IsDefault = false;

            if (wasDefault)
            {
                var replacement = await db.TaskLists
                    .Where(l => l.OwnerId == currentUser.UserId && l.DeletedAtUtc == null && l.Id != list.Id)
                    .OrderBy(l => l.CreatedAtUtc)
                    .FirstOrDefaultAsync(cancellationToken);
                if (replacement is not null)
                {
                    replacement.IsDefault = true;
                }
            }

            await db.SaveChangesAsync(cancellationToken);
        }
        return PayloadMapper.ToPayload(list);
    }
}
