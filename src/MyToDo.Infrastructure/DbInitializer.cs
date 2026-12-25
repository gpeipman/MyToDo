using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MyToDo.Infrastructure;

public static class DbInitializer
{
    /// <summary>
    /// Applies the InitialCreate migration. Per-user seed data (a default list) is created by the
    /// register command so that no shared dummy accounts or lists are inserted into a database.
    /// </summary>
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
