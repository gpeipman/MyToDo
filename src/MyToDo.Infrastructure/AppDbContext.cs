using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Domain;
using MyToDo.Domain.Entities;

namespace MyToDo.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<TaskList> TaskLists => Set<TaskList>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Subtask> Subtasks => Set<Subtask>();

    /// <summary>Stamps UpdatedAtUtc centrally so no handler can forget it.</summary>
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<IChangeTrackable>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
                entry.Entity.UpdatedAtUtc = now;
        }
        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<User>(e =>
        {
            e.ToTable("Users");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Email).IsRequired().HasMaxLength(320);
            e.Property(x => x.DisplayName).IsRequired().HasMaxLength(200);
            e.Property(x => x.PasswordHash).IsRequired();
            e.Property(x => x.PasswordSalt).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
        });

        b.Entity<TaskList>(e =>
        {
            e.ToTable("TaskLists");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Name).IsRequired().HasMaxLength(300);
            e.HasIndex(x => new { x.OwnerId, x.DeletedAtUtc });
            e.HasOne(x => x.Owner).WithMany(u => u.TaskLists)
                .HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Tasks).WithOne(t => t.List)
                .HasForeignKey(t => t.ListId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<TaskItem>(e =>
        {
            e.ToTable("Tasks");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Title).IsRequired().HasMaxLength(1000);
            e.Property(x => x.Notes).IsRequired();
            e.HasIndex(x => new { x.OwnerId, x.ListId });
            e.HasIndex(x => new { x.OwnerId, x.DueAtUtc });
            e.HasIndex(x => new { x.OwnerId, x.MyDay });
            e.HasIndex(x => new { x.OwnerId, x.DeletedAtUtc });
            e.HasOne(x => x.Owner).WithMany(u => u.Tasks)
                .HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Subtasks).WithOne(s => s.Task)
                .HasForeignKey(s => s.TaskId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Subtask>(e =>
        {
            e.ToTable("Subtasks");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Title).IsRequired().HasMaxLength(1000);
            e.HasIndex(x => new { x.OwnerId, x.TaskId });
            e.HasIndex(x => new { x.OwnerId, x.DeletedAtUtc });
            e.HasOne(x => x.Owner).WithMany(u => u.Subtasks)
                .HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
