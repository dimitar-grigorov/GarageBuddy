using System.Text.RegularExpressions;
using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Tests.Support;
using GarageBuddy.Vehicles.Catalogue;
using Microsoft.EntityFrameworkCore.Metadata;

namespace GarageBuddy.Tests.Modules;

public sealed partial class DatabaseTests(DatabaseProvider provider) : GarageTestBase(provider)
{
    private IEnumerable<IEntityType> Tables => Service<GarageDbContext>().Model.GetEntityTypes();

    [Test]
    public void The_migrations_are_up_to_date_with_the_code() =>
        Assert.That(Service<GarageDbContext>().Database.HasPendingModelChanges(), Is.False, "a migration is missing");

    [Test]
    public async Task Names_follow_the_habit_of_the_database()
    {
        var names = await Service<GarageDbContext>().Database.SqlQueryRaw<string>(
            """
            SELECT table_schema AS "Value" FROM information_schema.columns WHERE table_schema NOT IN ('pg_catalog', 'information_schema') AND table_name <> '__EFMigrationsHistory'
            UNION SELECT table_name FROM information_schema.columns WHERE table_schema NOT IN ('pg_catalog', 'information_schema') AND table_name <> '__EFMigrationsHistory'
            UNION SELECT column_name FROM information_schema.columns WHERE table_schema NOT IN ('pg_catalog', 'information_schema') AND table_name <> '__EFMigrationsHistory'
            """).ToListAsync();

        Assert.That(names, Has.Count.GreaterThan(50));
        Assert.That(names, Is.All.Matches(Provider == DatabaseProvider.PostgreSql ? SnakeCase() : PascalCase()));
        Assert.That(names, Does.Contain(Provider == DatabaseProvider.PostgreSql ? "customer_id" : "CustomerId"));
    }

    [Test]
    public async Task Our_records_are_deleted_neither_alone_nor_together_with_others()
    {
        var relations = Tables.Where(t => t.ClrType.IsAssignableTo(typeof(Entity))).SelectMany(t => t.GetForeignKeys()).ToList();

        Assert.That(relations, Is.Not.Empty);
        Assert.That(relations.Select(r => r.DeleteBehavior), Is.All.EqualTo(DeleteBehavior.Restrict));

        var db = Service<DbContext>();
        var brand = await CreateBrandAsync();
        db.Remove(await db.Set<Brand>().SingleAsync(b => b.Id == brand));
        Assert.That(() => db.SaveChangesAsync(), Throws.InvalidOperationException, "it can only be deactivated");
    }

    [Test]
    public void Every_text_has_a_limit_and_every_amount_a_precision()
    {
        var columns = Tables.Where(t => t.ClrType.IsAssignableTo(typeof(Entity))).SelectMany(t => t.GetProperties()).ToList();

        var texts = columns.Where(c => c.ClrType == typeof(string) && c.GetMaxLength() is null);

        // Without a precision an amount is rounded by SQL Server and not by PostgreSQL.
        var amounts = columns.Where(c => (Nullable.GetUnderlyingType(c.ClrType) ?? c.ClrType) == typeof(decimal) && c.GetPrecision() is null);

        Assert.That(texts.Concat(amounts).Select(c => $"{c.DeclaringType.DisplayName()}.{c.Name}"), Is.Empty);
    }

    [Test]
    public async Task A_mistake_in_the_connection_is_explained_without_a_part_of_the_password()
    {
        // Without quotes the second half of such a password looks like the name of a setting.
        var mistyped = new DatabaseSettings { Provider = Provider, ConnectionString = $"{Database.ConnectionString};Password=first;second=third" };

        var problem = (await DatabaseCheck.RunAsync(mistyped)).Errors.Single().Message;

        Assert.That(problem, Does.StartWith("The connection details cannot be read.").And.Not.Contain("second"));
    }

    [GeneratedRegex("^[a-z][a-z0-9]*(_[a-z0-9]+)*$")]
    private static partial Regex SnakeCase();

    [GeneratedRegex("^([A-Z][a-z0-9]*)+$|^dbo$")]
    private static partial Regex PascalCase();
}
