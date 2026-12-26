using GarageBuddy.Web;

return args switch
{
    ["healthcheck", ..] => await HealthCheck.RunAsync(),
    ["migrate", ..] => await Launcher.MigrateAsync(args),
    _ => await Launcher.RunAsync(args),
};
