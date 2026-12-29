using GarageBuddy.Infrastructure.Backup;

namespace GarageBuddy.UnitTests.Infrastructure.Backup;

public sealed class PostgreSqlToolsTests
{
    // Without PGSSLMODE pg_dump would send all data to a server whose certificate nobody has checked.
    [Test]
    public void GetEnvironment_ConnectionString_GivesTheToolsTheSameConnection()
    {
        var variables = PostgreSqlTools.GetEnvironment("Host=db.example.com;Port=6432;Database=garage;Username=ivan;Password=тайна;SSL Mode=VerifyFull");

        Assert.That(
            new[] { "PGHOST", "PGPORT", "PGDATABASE", "PGUSER", "PGPASSWORD", "PGSSLMODE", "PGSSLROOTCERT" }.Select(name => variables[name]),
            Is.EqualTo(["db.example.com", "6432", "garage", "ivan", "тайна", "verify-full", "system"]));
    }
}
