namespace GarageBuddy.Web;

internal static class SecurityHeaders
{
    public static void UseSecurityHeaders(this WebApplication app, SiteSettings site)
    {
        // Scripts only from our own files, so an entered text can never become a program. Pictures may be entered as an address.
        var policy = "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: https:; "
            + "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
        if (app.Environment.IsDevelopment())
        {
            // Visual Studio refreshes the page through a local socket.
            policy += "; connect-src 'self' ws://localhost:* wss://localhost:* http://localhost:*";
        }

        app.Use((context, next) =>
        {
            // At the last moment, because the answer to a failure starts with empty headers.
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
                    // For a year the browser refuses to open this address without https. Behind a proxy only the settings know that it is https.
                    headers.StrictTransportSecurity = "max-age=31536000";
                }

                // Customer data must not stay in the cache of a shared computer.
                if (context.User.Identity?.IsAuthenticated == true && !headers.ContainsKey("Cache-Control"))
                {
                    headers.CacheControl = "no-store";
                }

                return Task.CompletedTask;
            });
            return next(context);
        });
    }
}
