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
        services.AddScoped<WrongPasswords>();
        services.AddScoped<AccountService>();
        services.AddScoped<UserService>();
        services.AddScoped<AdministratorSetup>();

        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.ManageUsers, p => p.RequireRole(Roles.Administrator))
            .AddPolicy(Policies.ManageGarage, p => p.RequireRole(Roles.Administrator, Roles.Manager))
            .AddPolicy(Policies.Work, p => p.RequireRole(Roles.Administrator, Roles.Manager, Roles.Mechanic));

        services.Configure<PasswordHasherOptions>(options => options.IterationCount = 210_000);
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.FromMinutes(5));
        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(2));

        var identity = services.AddIdentity<User, Role>(options =>
            {
                options.User.RequireUniqueEmail = true;

                // The user name is the e-mail, and the usual list of letters refuses addresses such as o'brien@example.com.
                options.User.AllowedUserNameCharacters = string.Empty;

                options.Password.RequiredLength = PasswordRules.MinLength;
                options.Password.RequiredUniqueChars = 5;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                // Against tries from many places at once. Few tries from one place are the matter of WrongPasswords.
                options.Lockout.MaxFailedAccessAttempts = 50;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            })
            .AddPasswordValidator<PasswordRules>()
            .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromDays(14);
            options.SlidingExpiration = true;
        });

        return identity;
    }

    private sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
    {
        public Guid? Id =>
            Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    }
}
