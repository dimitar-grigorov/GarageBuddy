using GarageBuddy.IntegrationTests.Support;

namespace GarageBuddy.IntegrationTests.Application.Vehicles;

public sealed class BrandServiceTests(DatabaseProvider provider) : ServiceTestBase(provider)
{
    private BrandService Brands => GetService<BrandService>();

    [Test]
    public async Task CreateAsync_NameInOtherLetterCase_ReturnsAlreadyExists()
    {
        await CreateBrandAsync("Москвич");

        var result = await Brands.CreateAsync(new BrandInput { Name = "МОСКВИЧ" });

        Assert.That(result.Errors.Single().Code, Is.EqualTo("already_exists"));
    }

    [Test]
    public async Task ListAsync_SearchWithOtherLetterCaseAndWildcards_FindsTheTextAsWritten()
    {
        await CreateBrandAsync("Шкода 100% Електрик");
        await CreateBrandAsync("Шкода 100 Електрик");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await SearchAsync("шкода 100"), Has.Count.EqualTo(2));
            Assert.That(await SearchAsync("ШКОДА 100%"), Has.Count.EqualTo(1));
            Assert.That(await SearchAsync("_кода"), Is.Empty);
        }

        async Task<IReadOnlyList<BrandListItem>> SearchAsync(string text) => (await Brands.ListAsync(new PageRequest(0, 10, text))).Items;
    }

    // That the one already chosen stays in the list is seen in PageTests, where nothing changes in a form with deactivated choices.
    [Test]
    public async Task GetOptionsAsync_DeactivatedBrand_IsNotOffered()
    {
        var active = await CreateBrandAsync();
        var deactivated = (await Brands.CreateAsync(new BrandInput { Name = "Old brand", IsDeactivated = true })).Value;

        var options = await Brands.GetOptionsAsync();

        Assert.That(options.Select(o => o.Id), Does.Contain(active).And.Not.Contain(deactivated));
    }
}
