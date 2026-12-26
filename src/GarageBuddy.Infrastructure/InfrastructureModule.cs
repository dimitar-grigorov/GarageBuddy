using GarageBuddy.Access;
using GarageBuddy.Settings;
using GarageBuddy.Vehicles;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Infrastructure;

public static class InfrastructureModule
{
    /// <summary>All modules of the application with their database. A new module is added here.</summary>
    public static IServiceCollection AddGarageBuddy(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DatabaseSettings>(configuration.GetSection(DatabaseSettings.Section));
        services.Configure<MailSettings>(configuration.GetSection(MailSettings.Section));

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<ICurrentGarage, OnlyGarage>();
        services.TryAddScoped<IMailSender, SmtpMailSender>();
        services.AddScoped<AuditInterceptor>();
        services.AddScoped<GarageInstaller>();

        // The only place that decides which database a request works with. With many garages on one server it will ask ICurrentGarage.
        services.AddDbContext<GarageDbContext>((provider, options) =>
        {
            var settings = provider.GetRequiredService<IOptions<DatabaseSettings>>().Value;
            options
                .UseGarageDatabase(settings.Provider, settings.ToConnectionString())
                .AddInterceptors(provider.GetRequiredService<AuditInterceptor>());
        });
        services.AddScoped<DbContext>(provider => provider.GetRequiredService<GarageDbContext>());

        services.AddAccess().AddEntityFrameworkStores<GarageDbContext>();
        services.AddSettings();
        services.AddVehicles();
        return services;
    }

    private sealed class OnlyGarage : ICurrentGarage
    {
        public string Key => "main";
    }
}
