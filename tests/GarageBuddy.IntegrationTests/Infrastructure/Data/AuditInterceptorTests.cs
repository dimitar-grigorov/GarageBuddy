using GarageBuddy.Infrastructure.Data;
using GarageBuddy.IntegrationTests.Support;

namespace GarageBuddy.IntegrationTests.Infrastructure.Data;

public sealed class AuditInterceptorTests(DatabaseProvider provider) : ServiceTestBase(provider)
{
    [Test]
    public async Task SaveChangesAsync_NewAndChangedEntity_WritesWhoAndWhen()
    {
        var createdAt = Clock.GetUtcNow();
        var id = await CreateBrandAsync();
        Clock.Advance(TimeSpan.FromHours(3));
        await GetService<BrandService>().UpdateAsync(id, new BrandInput { Name = "Renamed", Version = 1 });

        var brand = await GetService<GarageDbContext>().Brands.SingleAsync(b => b.Id == id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((brand.CreatedAt, brand.CreatedBy), Is.EqualTo((createdAt, CurrentUserId)));
            Assert.That((brand.UpdatedAt, brand.UpdatedBy), Is.EqualTo((Clock.GetUtcNow(), CurrentUserId)));
        }
    }
}
