using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Web;

/// <summary>The garage itself, once it is set up.</summary>
internal static class GarageApp
{
    public static WebApplication Build(string[] args, Action<WebApplicationBuilder>? change = null)
    {
        var builder = WebParts.CreateBuilder(args, setup: false);
        change?.Invoke(builder);

        var services = builder.Services;
        var site = builder.Configuration.GetSection(SiteSettings.Section).Get<SiteSettings>() ?? new SiteSettings();

        services.AddGarageBuddy(builder.Configuration);
        services.Configure<SetupSettings>(builder.Configuration.GetSection(SetupSettings.Section));
        services.AddSingleton<PasswordResetMail>();
        AddKeys(services, new DataFolder(builder.Configuration, builder.Environment));

        // Every page is closed unless it says otherwise.
        services.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        services.Configure<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme, options =>
        {
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Home/Error/403";

            // Browsers tie a cookie with this prefix to the exact address. It works only over https.
            options.Cookie.Name = site.IsHttps ? "__Host-GarageBuddy" : "GarageBuddy";
            options.Cookie.SecurePolicy = site.IsHttps ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
        });

        var app = builder.Build();
        app.UseWebParts();

        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseExceptionHandler("/Home/Error/500");
        }

        app.UseStatusCodePagesWithReExecute("/Home/Error/{0}");
        if (site.IsHttps)
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        app.UseRouting();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapStaticAssets().AllowAnonymous();
        app.MapGet("/health/live", () => "ok").AllowAnonymous();
        app.MapGet("/health/ready", async (GarageDbContext db, CancellationToken cancellation) =>
            await db.Database.CanConnectAsync(cancellation) ? Results.Ok("ok") : Results.StatusCode(StatusCodes.Status503ServiceUnavailable)).AllowAnonymous();
        app.MapControllerRoute("area", "{area:exists}/{controller=Vehicle}/{action=Index}/{id?}").WithStaticAssets();
        app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();
        return app;
    }

    private static void AddKeys(IServiceCollection services, DataFolder data)
    {
        var keys = services.AddDataProtection().SetApplicationName("GarageBuddy").PersistKeysToFileSystem(data.Keys);
        if (OperatingSystem.IsWindows())
        {
            keys.ProtectKeysWithDpapi();
        }
    }
}
