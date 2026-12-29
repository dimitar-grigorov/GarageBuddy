using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Commands;

/// <summary>What the program can do besides opening the site. Every command returns the exit code.</summary>
internal static class CommandLine
{
    // "backup check", "healthcheck" and "make-password" are missing on purpose, because only Docker uses them.
    private const string Help = """
        The commands are:
          backup                   makes a backup now
          backup every-day         makes one every day, until it is stopped
          restore                  shows the backups
          restore <name>           brings the garage back from one of them
          migrate                  brings the database up to date
          reset-password <e-mail>  shows a link for a new password
        Without a command the site is opened. Settings, such as --DataFolder /data, come last.
        """;

    /// <summary>A command is a word. Settings begin with a dash, such as --urls.</summary>
    public static bool IsCommand(string[] args) => args.Length > 0 && !args[0].StartsWith('-');

    public static async Task<int> RunAsync(string[] args)
    {
        // The words of the command come first. From the first option on everything is a setting.
        string[] words = [.. args.TakeWhile(arg => !arg.StartsWith('-'))];
        var settings = args[words.Length..];

        try
        {
            return words switch
            {
                ["backup"] => await CommandHost.RunAsync<BackupCommand>(settings, (command, stop) => command.RunAsync(stop)),
                ["backup", "every-day"] => await DailyBackupCommand.RunAsync(settings),
                ["backup", "check"] => await CommandHost.RunAsync<BackupCheckCommand>(settings, (command, _) => Task.FromResult(command.Run())),
                ["restore"] => await CommandHost.RunAsync<RestoreCommand>(settings, (command, stop) => command.RunAsync(name: null, stop)),
                ["restore", var name] => await CommandHost.RunAsync<RestoreCommand>(settings, (command, stop) => command.RunAsync(name, stop)),
                ["migrate"] => await CommandHost.RunWithSiteServicesAsync<MigrateCommand>(settings, command => command.RunAsync()),
                ["reset-password"] => ShowHelp("After reset-password comes the e-mail of the account."),
                ["reset-password", var email] => await CommandHost.RunWithSiteServicesAsync<ResetPasswordCommand>(settings, command => command.RunAsync(email)),
                ["make-password"] => MakePasswordCommand.Run(),
                ["healthcheck"] => await HealthCheckCommand.RunAsync(),
                _ => ShowHelp($"There is no command {string.Join(' ', words)}."),
            };
        }
        catch (OptionsValidationException exception)
        {
            // A mistake in the settings. The one who installs the program needs the sentence and not the stack trace.
            Console.Error.WriteLine(string.Join(Environment.NewLine, exception.Failures));
            return 1;
        }
    }

    private static int ShowHelp(string problem)
    {
        Console.Error.WriteLine($"{problem} {Help}");
        return 1;
    }
}
