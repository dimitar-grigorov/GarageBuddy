using GarageBuddy.UnitTests.Support;
using GarageBuddy.Web.Commands;

namespace GarageBuddy.UnitTests.Web.Commands;

/// <summary>What the commands do is tested in IntegrationTests/Web/Commands and by the scripts in tests/docker.</summary>
public sealed class CommandLineTests : TempFolderTestBase
{
    [TestCase("backup", 1, "There is no database in the settings.")]
    [TestCase("restore", 0, "There are no backups yet.")]
    [TestCase("restore missing.dump", 1, "There is no backup missing.dump.")]
    [TestCase("repair", 1, "There is no command repair.")]
    [TestCase("migrate", 1, "There is no database in the settings.")]
    [TestCase("migrate --Mail:Port 0", 1, "Mail__Port must be a number from 1 to 65535.")]
    public async Task RunAsync_Command_SaysHowItEnded(string command, int expectedExitCode, string expectedOutput)
    {
        await using var output = new StringWriter();
        var (usualOutput, usualError) = (Console.Out, Console.Error);
        Console.SetOut(output);
        Console.SetError(output);
        try
        {
            var exitCode = await CommandLine.RunAsync([.. command.Split(' '), "--DataFolder", TempFolder.FullName, "--Backup:Folder", Path.Combine(TempFolder.FullName, "backups")]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(output.ToString(), Does.Contain(expectedOutput));
                Assert.That(exitCode, Is.EqualTo(expectedExitCode), "a script must not go on as if it were done");
            }
        }
        finally
        {
            Console.SetOut(usualOutput);
            Console.SetError(usualError);
        }
    }
}
