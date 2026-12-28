using GarageBuddy.Access;
using GarageBuddy.Infrastructure.Backup;
using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Infrastructure.Installation;
using GarageBuddy.Infrastructure.Mail;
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
        services.Configure<BackupSettings>(configuration.GetSection(BackupSettings.Section));

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IMailSender>(provider =>
        {
            var mail = provider.GetRequiredService<IOptions<MailSettings>>().Value;
            return mail.Folder.TrimToNull() is not null && mail.Host.TrimToNull() is null
                ? ActivatorUtilities.CreateInstance<FolderMailSender>(provider)
                : ActivatorUtilities.CreateInstance<SmtpMailSender>(provider);
        });
        services.AddScoped<AuditInterceptor>();
        services.AddScoped<GarageInstaller>();
        services.AddSingleton<GarageBackup>();

        // The only place that decides which database a request works with.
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
}
