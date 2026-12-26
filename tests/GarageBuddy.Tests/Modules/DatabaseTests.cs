using System.Text.RegularExpressions;

using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace GarageBuddy.Tests.Modules;

public sealed partial class DatabaseTests(DatabaseProvider provider) : GarageTests(provider)
{
    [Test]
    public async Task The_migrations_are_up_to_date_with_the_code() => await UseAsync((GarageDbContext db) =>
    {
        Assert.That(db.Database.HasPendingModelChanges(), Is.False, "a migration is missing");
        return Task.CompletedTask;
    });

    [Test]
    public async Task Names_follow_the_habit_of_the_database()
    {
        var names = await UseAsync((GarageDbContext db) => db.Database.SqlQueryRaw<string>(
            """
            SELECT table_schema AS "Value" FROM information_schema.columns WHERE table_schema NOT IN ('pg_catalog', 'information_schema') AND table_name <> '__EFMigrationsHistory'
            UNION SELECT table_name FROM information_schema.columns WHERE table_schema NOT IN ('pg_catalog', 'information_schema') AND table_name <> '__EFMigrationsHistory'
            UNION SELECT column_name FROM information_schema.columns WHERE table_schema NOT IN ('pg_catalog', 'information_schema') AND table_name <> '__EFMigrationsHistory'
            """).ToListAsync());

        Assert.That(names, Has.Count.GreaterThan(50));
        Assert.That(names, Is.All.Matches(Provider == DatabaseProvider.PostgreSql ? SnakeCase() : PascalCase()));
        Assert.That(names, Does.Contain(Provider == DatabaseProvider.PostgreSql ? "customer_id" : "CustomerId"));
    }

    [Test]
    public async Task Our_records_are_never_deleted_together_with_others() => await UseAsync((GarageDbContext db) =>
    {
        var keys = db.Model.GetEntityTypes().Where(e => typeof(Entity).IsAssignableFrom(e.ClrType)).SelectMany(e => e.GetForeignKeys()).ToList();

        Assert.That(keys, Is.Not.Empty);
        Assert.That(keys.Select(k => k.DeleteBehavior), Is.All.EqualTo(DeleteBehavior.Restrict));
        return Task.CompletedTask;
    });

    [Test]
    public async Task Every_text_has_a_limit_and_every_amount_a_precision() => await UseAsync((GarageDbContext db) =>
    {
        var texts = db.Model.GetEntityTypes().Where(e => typeof(Entity).IsAssignableFrom(e.ClrType))
            .SelectMany(e => e.GetProperties()).Where(p => p.ClrType == typeof(string) && p.GetMaxLength() is null)
            .Select(p => $"{p.DeclaringType.DisplayName()}.{p.Name}");

        // Without a precision an amount is rounded by SQL Server and not by PostgreSQL.
        var amounts = db.Model.GetEntityTypes().SelectMany(e => e.GetProperties())
            .Where(p => (Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType) == typeof(decimal) && p.GetPrecision() is null)
            .Select(p => $"{p.DeclaringType.DisplayName()}.{p.Name}");

        Assert.That(texts.Concat(amounts), Is.Empty);
        return Task.CompletedTask;
    });

    [Test]
    public async Task A_database_says_what_it_is()
    {
        var empty = TestServers.NewDatabase(Provider);
        try
        {
            Assert.That((await DatabaseCheck.RunAsync(empty)).Value, Is.EqualTo(DatabaseState.Missing));

            await using (var db = DatabaseOptions.CreateContext(Provider, empty.ToConnectionString()))
            {
                await db.GetService<IRelationalDatabaseCreator>().CreateAsync();
                Assert.That((await DatabaseCheck.RunAsync(empty)).Value, Is.EqualTo(DatabaseState.Empty));

                await db.Database.ExecuteSqlRawAsync("CREATE TABLE somebody_elses (id int)");
                Assert.That((await DatabaseCheck.RunAsync(empty)).Value, Is.EqualTo(DatabaseState.Foreign));
            }

            Assert.That((await DatabaseCheck.RunAsync(Database)).Value, Is.EqualTo(DatabaseState.GarageBuddy));

            await UseAsync((DbContext db) => db.Database.ExecuteSqlRawAsync(
                """INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion") VALUES ('29991231235959_FromTheFuture', '99.0')"""));
            Assert.That((await DatabaseCheck.RunAsync(Database)).Value, Is.EqualTo(DatabaseState.Newer));
        }
        finally
        {
            await UseAsync((DbContext db) => db.Database.ExecuteSqlRawAsync("""DELETE FROM "__EFMigrationsHistory" WHERE "MigrationId" LIKE '2999%'"""));
            await TestServers.DropAsync(empty);
        }
    }

    [Test]
    [CancelAfter(20_000)]
    public async Task A_refused_password_is_explained_at_once(CancellationToken cancellation)
    {
        var parts = new System.Data.Common.DbConnectionStringBuilder { ConnectionString = Database.ConnectionString, ["Password"] = "wrong" };
        var wrong = new DatabaseSettings { Provider = Provider, ConnectionString = parts.ConnectionString };

        var result = await DatabaseCheck.RunAsync(wrong, cancellation);

        Assert.That(result.Errors.Single().Message, Is.EqualTo("The server refused the user name or the password."));
    }

    [GeneratedRegex("^[a-z][a-z0-9]*(_[a-z0-9]+)*$")]
    private static partial Regex SnakeCase();

    [GeneratedRegex("^([A-Z][a-z0-9]*)+$|^dbo$")]
    private static partial Regex PascalCase();
}
