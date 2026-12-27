using GarageBuddy.Web;

return args switch
{
    ["healthcheck", ..] => await HealthCheck.RunAsync(),
    ["migrate", ..] => await Launcher.MigrateAsync(args),
    ["reset-password", var email, ..] => await Launcher.ResetPasswordAsync(args, email),
    _ => await Launcher.RunAsync(args),
};
