using GarageBuddy.Web.Backup;
using GarageBuddy.Web.Hosting;
using Microsoft.Extensions.Options;

try
{
    // What the program can do from the command line. Without a command it opens the site.
    return args switch
    {
        ["healthcheck", ..] => await HealthCheck.RunAsync(),
        ["migrate", ..] => await Launcher.MigrateAsync(args),
        ["reset-password", var email, ..] => await Launcher.ResetPasswordAsync(args, email),
        ["reset-password"] => Launcher.ShowCommands("After reset-password comes the e-mail of the account."),
        ["backup", "every-day", ..] => await BackupCommands.EveryDayAsync(args),
        ["backup", "check", ..] => await BackupCommands.CheckAsync(args),
        ["backup"] or ["backup", ['-', ..], ..] => await BackupCommands.MakeAsync(args),
        ["restore", .. var name] => await BackupCommands.RestoreAsync(args, name.FirstOrDefault()),
        ["make-password"] => PasswordFile.Make(),
        [] or [['-', ..], ..] => await Launcher.RunAsync(args),
        _ => Launcher.ShowCommands($"There is no command {string.Join(' ', args.TakeWhile(word => !word.StartsWith('-')))}."),
    };
}
catch (OptionsValidationException mistake)
{
    Console.Error.WriteLine(string.Join(Environment.NewLine, mistake.Failures));
    return 1;
}
