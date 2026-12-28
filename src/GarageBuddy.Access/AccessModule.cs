using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace GarageBuddy.Access;

public static class AccessModule
{
    /// <summary>Users, roles and sign-in. The caller only adds where the accounts are stored.</summary>
    public static IdentityBuilder AddAccess(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddMemoryCache();
        services.AddScoped<FailedLogins>();
        services.AddScoped<AccountService>();
        services.AddScoped<UserService>();
        services.AddScoped<AdministratorSetup>();

        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.ManageUsers, p => p.RequireRole(Roles.Administrator))
            .AddPolicy(Policies.ManageGarage, p => p.RequireRole(Roles.Administrator, Roles.Manager))
            .AddPolicy(Policies.Work, p => p.RequireRole(Roles.Administrator, Roles.Manager, Roles.Mechanic));

        // As OWASP advises, about twice the default of Identity.
        services.Configure<PasswordHasherOptions>(options => options.IterationCount = 210_000);

        // Every request reads the account again, so a new role, a taken one or a deactivation works from the next click.
        // With zero it would not, for a login from a time when the clock was ahead.
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.MinValue);
        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(AccessLimits.ResetLinkHours));

        var identity = services.AddIdentity<User, Role>(options =>
            {
                options.User.RequireUniqueEmail = true;

                // The user name is the e-mail, and the usual letters do not allow o'brien@example.com.
                options.User.AllowedUserNameCharacters = string.Empty;

                options.Password.RequiredLength = AccessLimits.MinPasswordLength;
                options.Password.RequiredUniqueChars = 5;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                // Against tries from many places at once. Few tries from one place are the matter of FailedLogins.
                options.Lockout.MaxFailedAccessAttempts = AccessLimits.MaxFailuresPerAccount;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(AccessLimits.LockoutMinutes);
            })
            .AddErrorDescriber<IdentityErrors>()
            .AddPasswordValidator<CommonPasswordValidator>()
            .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromDays(14);
            options.SlidingExpiration = true;

            // The cookie is not written again with every page: one that arrives after a logout would log the person in again.
            options.Events.OnValidatePrincipal = async context =>
            {
                await SecurityStampValidator.ValidatePrincipalAsync(context);
                context.ShouldRenew = false;
            };
        });

        return identity;
    }

    private sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
    {
        public Guid? Id =>
            Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    }
}
