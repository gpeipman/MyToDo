using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using SimpleCQRS;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Lists;

public sealed class UpdateListHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<UpdateListCommand, ListPayload>
{
    public async Task<ListPayload> Handle(UpdateListCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();
        var list = await db.TaskLists.FirstOrDefaultAsync(
            l => l.Id == request.Id && l.OwnerId == currentUser.UserId && l.DeletedAtUtc == null,
            cancellationToken) ?? throw new NotFoundException("List not found.");

        var name = (request.Request.Name ?? string.Empty).Trim();
        if (name.Length == 0) throw new BadRequestException("A list name is required.");

        var normalizedName = name.ToLowerInvariant();
        if (await db.TaskLists.AnyAsync(
                l => l.OwnerId == currentUser.UserId && l.DeletedAtUtc == null &&
                    l.Id != list.Id && l.Name.ToLower() == normalizedName,
                cancellationToken))
            throw new BadRequestException("A list with this name already exists.");

        var makeDefault = request.Request.IsDefault ?? list.IsDefault;
        if (!makeDefault && list.IsDefault)
            throw new BadRequestException("A default list cannot be unmarked. Make another list the default instead.");

        if (makeDefault && !list.IsDefault)
        {
            var others = await db.TaskLists
                .Where(l => l.OwnerId == currentUser.UserId && l.Id != list.Id && l.IsDefault && l.DeletedAtUtc == null)
                .ToListAsync(cancellationToken);
            foreach (var other in others)
            {
                other.IsDefault = false;
            }
        }

        list.Name = name;
        list.IsDefault = makeDefault;
        await db.SaveChangesAsync(cancellationToken);
        return PayloadMapper.ToPayload(list);
    }
}
