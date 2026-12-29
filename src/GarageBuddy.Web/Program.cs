using GarageBuddy.Application;
using GarageBuddy.Infrastructure;
using GarageBuddy.Infrastructure.Setup;
using GarageBuddy.Web;
using GarageBuddy.Web.Commands;
using GarageBuddy.Web.Infrastructure;

// With a command, such as "backup", the program does only that. The site does not open.
if (CommandLine.IsCommand(args))
{
    return await CommandLine.RunAsync(args);
}

// First the database is brought up to date. A new garage is set up in the browser, by a small application of its own.
var startup = await DatabaseStartup.RunAsync(args);
if (startup != StartupResult.Ready)
{
    return startup == StartupResult.Failed ? 1 : 0;
}

var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = ContentRoot.Find() });

// Add services to the container. This list has to be the same as in SiteServices.cs.
var dataFolder = builder.AddDataFolderAndSettings(args);
builder.AddApplicationServices();
builder.AddInfrastructureServices();
builder.AddWebServices(dataFolder);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UsePlainErrorPage();
}

app.UseTrustedProxies();
app.UseSecurityHeaders();
app.UseCookiePolicy();

// Numbers and dates in forms must not depend on the language of the server.
app.UseRequestLocalization("en-GB");

app.UseStatusCodePagesWithReExecute("/Home/Error/{0}");
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// ShortCircuit skips the login, which would read the database for every file.
app.MapStaticAssets().ShortCircuit();
app.MapHealthEndpoints();

// Without a route to the area Setup its pages do not exist here.
app.MapAreaControllerRoute("admin", "Admin", "Admin/{controller=Vehicle}/{action=Index}/{id?}").WithStaticAssets();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();

await app.RunAsync();
return 0;
