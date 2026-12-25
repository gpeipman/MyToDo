using Microsoft.EntityFrameworkCore;
using MyToDo.Domain.Entities;

namespace MyToDo.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<TaskList> TaskLists { get; }
    DbSet<TaskItem> Tasks { get; }
    DbSet<Subtask> Subtasks { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
