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
        services.AddGarageBackup(configuration);
        services.AddOptions<MailSettings>()
            .Bind(configuration.GetSection(MailSettings.Section))
            .Validate(mail => IsPort(mail.Port), "Mail__Port must be a number from 1 to 65535.")
            .Validate(mail => mail.Host.TrimToNull() is null || mail.From.TrimToNull() is not null, "Mail__From is empty. Write the address from which the mails come, because Mail__Host is filled in.")
            .ValidateOnStart();

        services.TryAddSingleton<IMailSender>(provider =>
        {
            var mail = provider.GetRequiredService<IOptions<MailSettings>>().Value;
            return mail.Folder.TrimToNull() is not null && mail.Host.TrimToNull() is null
                ? ActivatorUtilities.CreateInstance<FolderMailSender>(provider)
                : ActivatorUtilities.CreateInstance<SmtpMailSender>(provider);
        });
        services.AddScoped<AuditInterceptor>();
        services.AddScoped<GarageInstaller>();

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

    /// <summary>Only what a backup needs. The backup service has nothing else.</summary>
    public static IServiceCollection AddGarageBackup(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseSettings>()
            .Bind(configuration.GetSection(DatabaseSettings.Section))
            .Validate(database => database.Port is not { } port || IsPort(port), "Database__Port must be a number from 1 to 65535.")
            .ValidateOnStart();
        services.AddOptions<BackupSettings>().Bind(configuration.GetSection(BackupSettings.Section)).ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<GarageBackup>();
        return services;
    }

    private static bool IsPort(int number) => number is > 0 and <= 65535;
}
