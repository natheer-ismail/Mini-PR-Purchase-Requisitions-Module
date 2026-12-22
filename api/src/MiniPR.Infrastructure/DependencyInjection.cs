using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MiniPR.Application.Interfaces.Persistence;
using MiniPR.Application.Interfaces.Services;
using MiniPR.Infrastructure.Persistence;
using MiniPR.Infrastructure.Persistence.Seed;
using MiniPR.Infrastructure.Persistence.Services;

namespace MiniPR.Infrastructure;

/// <summary>
/// Registers infrastructure layer services in the dependency injection container.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'DefaultConnection' was not found. Configure it via User Secrets or environment variables.");
        }

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IApplicationDbContext>(sp =>
            sp.GetRequiredService<ApplicationDbContext>());

        services.AddScoped<IRequestNumberGenerator, PostgresRequestNumberGenerator>();
        services.AddScoped<DatabaseSeeder>();

        return services;
    }
}
