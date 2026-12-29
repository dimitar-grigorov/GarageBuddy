using System.Diagnostics;
using System.Globalization;
using Npgsql;

namespace GarageBuddy.Infrastructure.Backup;

/// <summary>Runs pg_dump and pg_restore, which come with PostgreSQL, and says why one of them has failed.</summary>
internal static class PostgreSqlTools
{
    /// <summary>It gives up when somebody else holds a table for a minute, for example an upgrade of the database.</summary>
    public static Task<Result> DumpAsync(string database, string file, CancellationToken cancellationToken) =>
        RunAsync("pg_dump", database, ["--format=custom", "--lock-wait-timeout=60s", $"--file={file}"], cancellationToken);

    /// <summary>Everything or nothing. Whoever restores becomes the owner, because the old one may not exist here.</summary>
    public static Task<Result> RestoreAsync(string database, string file, CancellationToken cancellationToken)
    {
        return RunAsync(
            "pg_restore",
            database,
            ["--single-transaction", "--no-owner", "--no-acl", $"--dbname={new NpgsqlConnectionStringBuilder(database).Database}", file],
            cancellationToken);
    }

    /// <summary>The connection as the tools understand it. In the environment, because everybody on the computer can read a command line.</summary>
    internal static Dictionary<string, string> GetEnvironment(string database)
    {
        var from = new NpgsqlConnectionStringBuilder(database);
        if (from.Host?.Contains(',', StringComparison.Ordinal) == true || from.SslPassword is not null)
        {
            throw new NotSupportedException("Backups do not work with several hosts or with a password for the key in the connection string.");
        }

        var all = new Dictionary<string, string?>
        {
            ["PGHOST"] = from.Host,
            ["PGPORT"] = from.Port.ToString(CultureInfo.InvariantCulture),
            ["PGDATABASE"] = from.Database,
            ["PGUSER"] = from.Username,
            ["PGPASSWORD"] = from.Password,
            ["PGOPTIONS"] = from.Options,
            ["PGCONNECT_TIMEOUT"] = from.Timeout.ToString(CultureInfo.InvariantCulture),
            ["PGSSLMODE"] = from.SslMode switch { SslMode.VerifyCA => "verify-ca", SslMode.VerifyFull => "verify-full", var mode => $"{mode}".ToLowerInvariant() },
            ["PGSSLCERT"] = from.SslCertificate,
            ["PGSSLKEY"] = from.SslKey,

            // The program trusts the certificates of the system by itself, the tools have to be told.
            ["PGSSLROOTCERT"] = from.RootCertificate ?? (from.SslMode == SslMode.VerifyFull ? "system" : null),
        };
        return all.Where(option => !string.IsNullOrEmpty(option.Value)).ToDictionary(option => option.Key, option => option.Value!);
    }

    private static async Task<Result> RunAsync(string tool, string database, string[] arguments, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(tool, ["--no-password", .. arguments]) { RedirectStandardError = true };
        foreach (var (name, value) in GetEnvironment(database))
        {
            start.Environment[name] = value;
        }

        using var process = Process.Start(start)!;
        try
        {
            // Read before waiting for the end, because a tool stops when nobody takes what it writes.
            var errorOutput = await process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);

            // Only the exit code tells how it ended. Warnings come the same way as errors.
            return process.ExitCode == 0 ? Result.Success : new Error("backup_tool", Summarize(errorOutput));
        }
        finally
        {
            // A forgotten pg_dump would hold the tables of the garage.
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit();
            }
        }
    }

    private static string Summarize(string errorOutput)
    {
        if (errorOutput.Contains("No space left on device", StringComparison.Ordinal))
        {
            // "ERROR:" stands before what the server says. Without it the tool speaks about its own file.
            var isFromServer = errorOutput.Contains("ERROR:", StringComparison.Ordinal);
            return isFromServer ? "The disk of the database is full." : "The disk with the backups is full.";
        }

        // The first two lines say what and why. After them comes the whole command that has failed.
        var lines = errorOutput.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', lines.Take(2));
    }
}
