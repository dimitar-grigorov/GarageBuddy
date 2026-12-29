namespace GarageBuddy.Web.Infrastructure;

internal static class PlainErrorPageExtensions
{
    private const string Html = """
        <!DOCTYPE html>
        <html lang="en">
        <head><meta name="viewport" content="width=device-width, initial-scale=1"><meta name="color-scheme" content="light dark"><title>Error - GarageBuddy</title></head>
        <body style="font-family: system-ui, sans-serif; margin: 3rem auto; max-width: 30rem; padding: 0 1rem">
        <h1>Something went wrong</h1><p>The details are in the program's log. Try again in a minute.</p><p><a href="/">Home</a></p>
        </body>
        </html>
        """;

    /// <summary>For unhandled exceptions. Not an ordinary page: it would go through the login again, which reads the account from the database, and that may be what has failed.</summary>
    public static WebApplication UsePlainErrorPage(this WebApplication app)
    {
        app.UseExceptionHandler(error => error.Run(context =>
        {
            context.Response.ContentType = "text/html; charset=utf-8";
            return context.Response.WriteAsync(Html);
        }));
        return app;
    }
}
