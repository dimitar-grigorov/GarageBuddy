namespace GarageBuddy.IntegrationTests.Support;

/// <summary>Tests that begin on a server without a database. Every one of them runs twice, once on each server.</summary>
[TestFixture(DatabaseProvider.PostgreSql)]
[TestFixture(DatabaseProvider.SqlServer)]
public abstract class EmptyServerTestBase(DatabaseProvider provider) : WebAppTestBase(provider)
{
    [TearDown]
    public Task DropDatabaseAfterTestAsync() => DropDatabaseAsync();
}
