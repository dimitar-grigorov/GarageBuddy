using GarageBuddy.Infrastructure.Files;
using GarageBuddy.UnitTests.Support;
using Microsoft.Extensions.Hosting;

namespace GarageBuddy.UnitTests.Infrastructure.Files;

public sealed class DataFolderTests : TempFolderTestBase
{
    // The password of the database and the keys of the login cookies are there.
    [Test]
    public void Open_FolderIsMissing_CreatesOneThatOnlyTheProgramCanRead()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { ContentRootPath = TempFolder.FullName });

        var folder = new DirectoryInfo(DataFolder.Open(builder.Configuration, builder.Environment).FullName);

        if (OperatingSystem.IsWindows())
        {
            Assert.That(folder.GetAccessControl().AreAccessRulesProtected, Is.True, "nothing comes from the folder above");
        }
        else
        {
            Assert.That(folder.UnixFileMode, Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute));
        }
    }
}
