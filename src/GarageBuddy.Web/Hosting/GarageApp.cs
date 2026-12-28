using GarageBuddy.Infrastructure;
using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Web.Backup;
using GarageBuddy.Web.Mail;
using GarageBuddy.Web.Setup;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Web.Hosting;

/// <summary>The garage itself, once it is set up.</summary>
internal static class GarageApp
{
    public static WebApplication Build(string[] args, Action<WebApplicationBuilder>? change = null)
    {
        var builder = WebDefaults.CreateBuilder(args, setup: false, out var data);
        change?.Invoke(builder);

        var services = builder.Services;
        var site = builder.Configuration.GetSection(SiteSettings.Section).Get<SiteSettings>() ?? new SiteSettings();

        services.AddGarageBuddy(builder.Configuration);
        services.Configure<SetupSettings>(builder.Configuration.GetSection(SetupSettings.Section));
        services.AddSingleton<PasswordResetMail>();
        services.AddSingleton<BackupMonitor>();

        // For a browser two garages on one computer are one site, so each names and signs its cookies differently.
        var name = $"GarageBuddy-{data.GarageId}";
        AddKeys(services, data.Keys, name);

        // Every page is closed unless it says otherwise.
        services.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        services.Configure<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme, options =>
        {
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Home/Error/403";

            // Browsers tie a cookie with this prefix to the exact address. It works only over https.
            options.Cookie.Name = site.IsHttps ? $"__Host-{name}" : name;
        });

        var app = builder.Build();
        app.UseWebDefaults();

        // It counts the time from the start of the program, not from the first opened page.
        app.Services.GetRequiredService<BackupMonitor>();

        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UsePlainErrorPage();
        }

        app.UseStatusCodePagesWithReExecute("/Home/Error/{0}");
        app.UseRouting();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();

        // These do not wait for the login, which reads the database.
        app.MapStaticAssets().ShortCircuit();
        app.MapGet("/health/live", () => "ok").ShortCircuit();
        app.MapGet("/health/ready", async (GarageDbContext db, CancellationToken cancellationToken) =>
            await db.Database.CanConnectAsync(cancellationToken) ? Results.Ok("ok") : Results.Text("The database does not answer.", statusCode: StatusCodes.Status503ServiceUnavailable)).ShortCircuit();
        app.MapControllerRoute("area", "{area:exists}/{controller=Vehicle}/{action=Index}/{id?}").WithStaticAssets();
        app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();
        return app;
    }

    private static void AddKeys(IServiceCollection services, DirectoryInfo folder, string name)
    {
        var keys = services.AddDataProtection().SetApplicationName(name).PersistKeysToFileSystem(folder);
        if (OperatingSystem.IsWindows())
        {
            keys.ProtectKeysWithDpapi();
        }
    }
}
