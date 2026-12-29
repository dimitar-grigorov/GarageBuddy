using GarageBuddy.Infrastructure.Data;
using GarageBuddy.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore.Metadata;

namespace GarageBuddy.IntegrationTests.Infrastructure.Data;

/// <summary>The rules for every table and every save. A new table is included without a change here. A missing migration already stops <see cref="ServiceTestBase"/>.</summary>
public sealed class GarageDbContextTests(DatabaseProvider provider) : ServiceTestBase(provider)
{
    private IEnumerable<IEntityType> OurEntityTypes => GetService<GarageDbContext>().Model.GetEntityTypes().Where(t => t.ClrType.IsAssignableTo(typeof(Entity)));

    [Test]
    public void Model_TextsAndAmounts_HaveALengthAndAPrecision()
    {
        var columns = OurEntityTypes.SelectMany(t => t.GetFlattenedProperties()).ToList();

        var texts = columns.Where(c => c.ClrType == typeof(string) && c.GetMaxLength() is null);

        // Without a precision an amount is rounded by SQL Server and not by PostgreSQL.
        var amounts = columns.Where(c => (Nullable.GetUnderlyingType(c.ClrType) ?? c.ClrType) == typeof(decimal) && c.GetPrecision() is null);

        Assert.That(texts.Concat(amounts).Select(c => $"{c.DeclaringType.DisplayName()}.{c.Name}"), Is.Empty);
    }

    [Test]
    public void Model_ForeignKeys_NeverDeleteOtherRows()
    {
        var foreignKeys = OurEntityTypes.SelectMany(t => t.GetForeignKeys()).ToList();

        Assert.That(foreignKeys, Is.Not.Empty);
        Assert.That(foreignKeys.Select(k => k.DeleteBehavior), Is.All.EqualTo(DeleteBehavior.Restrict));
    }

    [Test]
    public async Task SaveChangesAsync_RemovedEntity_Throws()
    {
        var db = GetService<GarageDbContext>();
        var brand = await CreateBrandAsync();
        db.Remove(await db.Brands.SingleAsync(b => b.Id == brand));

        Assert.That(() => db.SaveChangesAsync(), Throws.InvalidOperationException, "it can only be deactivated");
    }

    [Test]
    public async Task Work_ConnectionsClosedByTheServer_IsRepeated()
    {
        await CloseConnectionsAsync();
        var brand = await GetService<BrandService>().CreateAsync(new BrandInput { Name = CreateUniqueName("Brand") });

        await CloseConnectionsAsync();
        var read = await GetService<BrandService>().GetForEditAsync(brand.Value);

        await CloseConnectionsAsync();
        var user = await GetService<UserService>().CreateAsync(new UserInput { Email = "repeated@example.com", Password = Password, Roles = [Roles.Mechanic] });

        await CloseConnectionsAsync();
        var edited = await EditUserAsync(user.Value, input => input.Roles = [Roles.Manager]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(read, Is.Not.Null);
            Assert.That(edited.Succeeded, Is.True);
            Assert.That((await GetService<UserService>().GetForEditAsync(user.Value))!.Roles, Is.EqualTo([Roles.Manager]));
        }
    }

    // What a restart of the server leaves behind: connections that wait in the pool and do not work any more.
    private async Task CloseConnectionsAsync()
    {
        // Without the pool, otherwise this would take the waiting connection and leave it alive.
        await using var db = GarageDbContextFactory.Create(Provider, $"{Database.ToConnectionString()};Pooling=false");
        await db.Database.ExecuteSqlRawAsync(Provider == DatabaseProvider.PostgreSql
            ? "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = current_database() AND pid <> pg_backend_pid()"
            : "ALTER DATABASE CURRENT SET SINGLE_USER WITH ROLLBACK IMMEDIATE; ALTER DATABASE CURRENT SET MULTI_USER");
    }
}
