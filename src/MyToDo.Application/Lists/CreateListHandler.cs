using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using SimpleCQRS;
using MyToDo.Application.Dtos;
using MyToDo.Domain.Entities;

namespace MyToDo.Application.Lists;

public sealed class CreateListHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<CreateListCommand, ListPayload>
{
    public async Task<ListPayload> Handle(CreateListCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) throw new UnauthorizedAppException();
        var name = (request.Request.Name ?? string.Empty).Trim();
        if (name.Length == 0) throw new BadRequestException("A list name is required.");

        var normalizedName = name.ToLowerInvariant();
        if (await db.TaskLists.AnyAsync(
                l => l.OwnerId == currentUser.UserId && l.DeletedAtUtc == null &&
                    l.Name.ToLower() == normalizedName,
                cancellationToken))
            throw new BadRequestException("A list with this name already exists.");

        var makeDefault = request.Request.IsDefault ?? false;

        var now = DateTime.UtcNow;
        var list = new TaskList
        {
            Id = Guid.NewGuid(),
            OwnerId = currentUser.UserId,
            Name = name,
            IsDefault = makeDefault,
            CreatedAtUtc = now
        };

        if (makeDefault)
        {
            var others = await db.TaskLists
                .Where(l => l.OwnerId == currentUser.UserId && l.IsDefault && l.DeletedAtUtc == null)
                .ToListAsync(cancellationToken);
            foreach (var other in others)
            {
                other.IsDefault = false;
            }
        }

        db.TaskLists.Add(list);
        await db.SaveChangesAsync(cancellationToken);
        return PayloadMapper.ToPayload(list);
    }
}
