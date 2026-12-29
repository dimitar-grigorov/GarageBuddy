using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace GarageBuddy.Infrastructure.Identity.Services;

/// <summary>The user of the request that is being answered.</summary>
internal sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid? Id =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
