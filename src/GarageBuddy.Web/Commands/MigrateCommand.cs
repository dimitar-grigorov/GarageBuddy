using GarageBuddy.Infrastructure.Setup;

namespace GarageBuddy.Web.Commands;

/// <summary>"migrate" brings the database up to date and does not open the site. Whoever runs it has a backup of their own.</summary>
internal sealed class MigrateCommand(DatabaseInitializer databaseInitializer)
{
    public async Task<int> RunAsync()
    {
        var result = await databaseInitializer.MigrateAsync();
        return result == StartupResult.Failed ? 1 : 0;
    }
}
