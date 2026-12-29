using GarageBuddy.Infrastructure.Backup;
using GarageBuddy.Infrastructure.Data;
using GarageBuddy.Infrastructure.Data.Connection;
using GarageBuddy.Infrastructure.Data.Interceptors;
using GarageBuddy.Infrastructure.Data.Seeding;
using GarageBuddy.Infrastructure.Identity;
using GarageBuddy.Infrastructure.Identity.Constants;
using GarageBuddy.Infrastructure.Identity.Entities;
using GarageBuddy.Infrastructure.Identity.Services;
using GarageBuddy.Infrastructure.Identity.Validators;
using GarageBuddy.Infrastructure.Mail;
using GarageBuddy.Infrastructure.Setup;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Everything in this project, one method for each part.</summary>
    public static void AddInfrastructureServices(this IHostApplicationBuilder builder)
    {
        builder.AddDatabaseSettings();
        builder.AddDatabase();
        builder.AddIdentityServices();
        builder.AddMail();
        builder.AddBackup();
        builder.AddSetup();
    }

    /// <summary>Only where the database is. The backup service and the setup need nothing more.</summary>
    public static void AddDatabaseSettings(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<DatabaseSettings>()
            .BindConfiguration(DatabaseSettings.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
    }

    /// <summary>For the site and for the backup service, which has only this and the settings of the database.</summary>
    public static void AddBackup(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<BackupSettings>().BindConfiguration(BackupSettings.SectionName).ValidateOnStart();
        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<BackupService>();
        builder.Services.AddSingleton<BackupMonitor>();
        builder.Services.AddSingleton(provider =>
        {
            var folder = provider.GetRequiredService<IOptions<BackupSettings>>().Value.Folder;
            var environment = provider.GetRequiredService<IHostEnvironment>();
            return new BackupFolder(Path.GetFullPath(folder, environment.ContentRootPath));
        });
    }

    private static void AddDatabase(this IHostApplicationBuilder builder)
    {
        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddScoped<AuditInterceptor>();
        builder.Services.AddDbContext<GarageDbContext>((provider, options) =>
        {
            var settings = provider.GetRequiredService<IOptions<DatabaseSettings>>().Value;
            options
                .UseDatabase(settings.Provider, settings.ToConnectionString())
                .EnableRetryOnFailure(settings.Provider)
                .AddInterceptors(provider.GetRequiredService<AuditInterceptor>());
        });
        builder.Services.AddScoped<IGarageDbContext>(provider => provider.GetRequiredService<GarageDbContext>());
    }

    /// <summary>Users, roles and passwords. The login cookie belongs to the site, which configures it.</summary>
    private static void AddIdentityServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentUser, CurrentUser>();
        builder.Services.AddScoped<AccountService>();
        builder.Services.AddScoped<UserService>();
        builder.Services.AddScoped<IIdentityService, IdentityService>();

        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(Policies.ManageUsers, p => p.RequireRole(Roles.Administrator))
            .AddPolicy(Policies.ManageGarage, p => p.RequireRole(Roles.Administrator, Roles.Manager))
            .AddPolicy(Policies.WorkInGarage, p => p.RequireRole(Roles.Administrator, Roles.Manager, Roles.Mechanic));

        // OWASP recommendation for PBKDF2 with SHA-512. The Identity default is 100,000.
        builder.Services.Configure<PasswordHasherOptions>(options => options.IterationCount = 210_000);

        // Check the account on every request, so a role change or deactivation applies at once.
        // MinValue, because zero skips cookies issued while the server clock was ahead.
        builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.MinValue);
        builder.Services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(AccountLimits.ResetLinkHours));

        builder.Services.AddIdentity<User, Role>(options =>
            {
                options.User.RequireUniqueEmail = true;

                // Allow any character: the user name is the e-mail, and the default list rejects o'brien@example.com.
                options.User.AllowedUserNameCharacters = string.Empty;

                options.Password.RequiredLength = AccountLimits.MinPasswordLength;
                options.Password.RequiredUniqueChars = 5;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                options.Lockout.MaxFailedAccessAttempts = AccountLimits.MaxFailedLogins;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(AccountLimits.LockoutMinutes);
            })
            .AddErrorDescriber<EmailIdentityErrorDescriber>()
            .AddPasswordValidator<CommonPasswordValidator>()
            .AddDefaultTokenProviders()
            .AddEntityFrameworkStores<GarageDbContext>();
    }

    private static void AddMail(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<MailSettings>()
            .BindConfiguration(MailSettings.SectionName)
            .ValidateDataAnnotations()
            .Validate(mail => mail.Host is null || mail.From is not null, "Mail__From is empty. Write the address from which the mails come, because Mail__Host is filled in.")
            .ValidateOnStart();
        builder.Services.AddSingleton<IMailSender, SmtpMailSender>();
    }

    private static void AddSetup(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<SetupSettings>().BindConfiguration(SetupSettings.SectionName).ValidateOnStart();
        builder.Services.AddSingleton<DatabaseInitializer>();
        builder.Services.AddScoped<GarageSetupService>();
        builder.Services.AddScoped<RolesSeeder>();
        builder.Services.AddScoped<CatalogueSeeder>();
        builder.Services.AddScoped<DemoCustomersSeeder>();
    }
}
