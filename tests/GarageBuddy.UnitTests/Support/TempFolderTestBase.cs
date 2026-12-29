namespace GarageBuddy.UnitTests.Support;

/// <summary>Every test has an empty folder of its own, which is removed after it.</summary>
public abstract class TempFolderTestBase
{
    protected DirectoryInfo TempFolder { get; private set; } = null!;

    [SetUp]
    public void CreateTempFolder() => TempFolder = Directory.CreateTempSubdirectory("garagebuddy-test-");

    [TearDown]
    public void DeleteTempFolder() => TempFolder.Delete(recursive: true);
}
