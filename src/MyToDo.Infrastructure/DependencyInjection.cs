using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MyToDo.Application.Abstractions;

namespace MyToDo.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration, bool configureSqlServer = true)
    {
        if (configureSqlServer)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException(
                    "ConnectionStrings:DefaultConnection is not configured. "
                    + "The application will not start without a database connection string.");

            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(connectionString));
        }
        else
        {
            // Integration tests replace these registrations with a shared in-memory SQLite provider.
            services.AddDbContext<AppDbContext>();
        }
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        var iterations = int.TryParse(configuration["PasswordHashing:Iterations"], out var configured) && configured > 0
            ? configured
            : PasswordHasher.DefaultIterations;
        services.AddSingleton<IPasswordHasher>(_ => new PasswordHasher(iterations));
        return services;
    }
}
