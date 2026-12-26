using System.Security.Claims;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Access;

/// <summary>
/// Ties a sign-in to one garage. When one server hosts many garages, a cookie from one of them must not open another.
/// </summary>
internal static class GarageClaim
{
    public const string Type = "garage";

    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var garage = context.HttpContext.RequestServices.GetRequiredService<ICurrentGarage>();
        if (context.Principal?.FindFirstValue(Type) != garage.Key)
        {
            context.RejectPrincipal();
            return;
        }

        await SecurityStampValidator.ValidatePrincipalAsync(context);
    }
}

internal sealed class GarageClaimsFactory(
    UserManager<User> users, RoleManager<Role> roles, IOptions<IdentityOptions> options, ICurrentGarage garage)
    : UserClaimsPrincipalFactory<User, Role>(users, roles, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(User user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(GarageClaim.Type, garage.Key));
        return identity;
    }
}
