using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using MiniPR.Application.Interfaces.Services;
using MiniPR.Application.Services;

namespace MiniPR.Application;

/// <summary>
/// Registers application layer services and validators in the dependency injection container.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IPurchaseRequestService, PurchaseRequestService>();
        services.AddScoped<ILookupService, LookupService>();

        return services;
    }
}
