using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Infrastructure;

/// <summary>The headers that tell the browser what these pages may do.</summary>
internal static class SecurityHeadersExtensions
{
    public static WebApplication UseSecurityHeaders(this WebApplication app)
    {
        var site = app.Services.GetRequiredService<IOptions<SiteSettings>>().Value;

        // Scripts only from our own files, so that text entered by somebody can never run as one.
        var policy = "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: https:; "
            + "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
        if (app.Environment.IsDevelopment())
        {
            // Visual Studio refreshes the page through a local socket.
            policy += "; connect-src 'self' ws://localhost:* wss://localhost:* http://localhost:*";
        }

        app.Use((context, next) =>
        {
            // In OnStarting, because the exception handler clears the headers that are already set.
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.ContentSecurityPolicy = policy;
                headers.XContentTypeOptions = "nosniff";
                headers.XFrameOptions = "DENY";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["Permissions-Policy"] = "geolocation=(self), camera=(self), microphone=(), payment=(), usb=()";
                headers["Cross-Origin-Opener-Policy"] = "same-origin";
                if (site.IsHttps && !site.IsLocal)
                {
                    // Not UseHsts: it looks at the request, which is plain http behind a proxy that is not in the settings.
                    headers.StrictTransportSecurity = "max-age=31536000";
                }

                // Pages with customer data must not stay in the cache of a shared computer. Scripts and styles have their own rule,
                // which until the next build calls a changed script "not modified": github.com/dotnet/aspnetcore/pull/70350
                if (app.Environment.IsDevelopment() || !headers.ContainsKey("Cache-Control"))
                {
                    headers.CacheControl = "no-store";
                }

                return Task.CompletedTask;
            });
            return next(context);
        });
        return app;
    }
}
