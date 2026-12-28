using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Tests.Support;
using GarageBuddy.Vehicles.Catalogue;

namespace GarageBuddy.Tests.Modules;

public sealed class CatalogueTests(DatabaseProvider provider) : GarageTestBase(provider)
{
    private BrandService Brands => Service<BrandService>();

    private BrandModelService Models => Service<BrandModelService>();

    private VehicleTypeService<FuelType> FuelTypes => Service<VehicleTypeService<FuelType>>();

    [Test]
    public async Task The_same_name_with_other_letter_case_is_refused()
    {
        await CreateBrandAsync("Москвич Test");
        await FuelTypes.CreateAsync(new VehicleTypeInput { Name = "Дизел Euro" });

        var brand = await Brands.CreateAsync(new BrandInput { Name = "МОСКВИЧ test" });
        var type = await FuelTypes.CreateAsync(new VehicleTypeInput { Name = "ДИЗЕЛ euro" });

        Assert.That(brand.Errors.Single().Code, Is.EqualTo("already_exists"));
        Assert.That(type.Errors.Single().Code, Is.EqualTo("already_exists"));

        // Two people at the same moment pass the check above, so the database has to refuse it too.
        var db = Service<DbContext>();
        db.Add(new Brand { Name = "МОСКВИЧ test" });
        Assert.That(() => db.SaveChangesAsync(), Throws.InstanceOf<DbUpdateException>());
    }

    [Test]
    public async Task Searching_ignores_letter_case_and_takes_signs_literally()
    {
        await CreateBrandAsync("Шкода 100% Електрик");
        await CreateBrandAsync("Шкода 100 Електрик");

        Assert.That(await SearchAsync("шкода 100"), Has.Count.EqualTo(2));
        Assert.That(await SearchAsync("ШКОДА 100%"), Has.Count.EqualTo(1));
        Assert.That(await SearchAsync("_кода"), Is.Empty);

        async Task<IReadOnlyList<BrandListItem>> SearchAsync(string text) => (await Brands.ListAsync(new PageRequest(0, 10, text))).Items;
    }

    [Test]
    public async Task A_long_list_comes_in_pages()
    {
        var brand = await CreateBrandAsync("Paged brand");
        foreach (var name in new[] { "Paged 3", "Paged 1", "Paged 5", "Paged 2", "Paged 4" })
        {
            await CreateModelAsync(brand, name);
        }

        var second = await Models.ListAsync(new PageRequest(2, 2), brand);
        var byBrand = await Models.ListAsync(new PageRequest(0, 10, "paged BRAND"));
        var byName = await Models.ListAsync(new PageRequest(0, 10, "paged 4"));

        Assert.That(second.Items.Select(m => m.Name), Is.EqualTo(["Paged 3", "Paged 4"]));
        Assert.That(second.Total, Is.EqualTo(5));
        Assert.That(byBrand.Total, Is.EqualTo(5), "the name of the brand finds its models too");
        Assert.That(byName.Items.Select(m => (m.Name, m.BrandName, m.IsActive)), Is.EqualTo([("Paged 4", "Paged brand", true)]));
        Assert.That(new PageRequest(-5, 1_000_000), Has.Property(nameof(PageRequest.Take)).EqualTo(200).And.Property(nameof(PageRequest.Skip)).EqualTo(0), "nobody can ask for everything");
    }

    [Test]
    public async Task Two_brands_may_have_models_with_one_name()
    {
        await CreateModelAsync(await CreateBrandAsync(), "Combo");
        var brand = await CreateBrandAsync();

        var first = await Models.CreateAsync(new BrandModelInput { BrandId = brand, Name = "Combo" });
        var second = await Models.CreateAsync(new BrandModelInput { BrandId = brand, Name = "COMBO" });

        Assert.That(first.Succeeded, Is.True);
        Assert.That(second.Errors.Single().Code, Is.EqualTo("already_exists"));
    }

    [Test]
    public async Task A_model_in_use_stays_with_its_brand()
    {
        var brand = await CreateBrandAsync();
        var model = await CreateModelAsync(brand);
        var input = (await Models.FindAsync(model))!;
        input.BrandId = await CreateBrandAsync();
        await Service<VehicleService>().CreateAsync(new VehicleInput { CustomerId = await CreateCustomerAsync(), BrandId = brand, BrandModelId = model });

        var refused = await Models.UpdateAsync(model, input);
        input.BrandId = brand;
        input.Name = Unique("Renamed");
        var renamed = await Models.UpdateAsync(model, input);

        Assert.That(refused.Errors.Single().Code, Is.EqualTo("model_in_use"));
        Assert.That(renamed.Succeeded, Is.True);
        Assert.That((await Models.FindAsync(model))!.Name, Is.EqualTo(input.Name));
    }

    [Test]
    public async Task What_is_deactivated_is_offered_only_where_it_was_already_chosen()
    {
        var brand = await CreateBrandAsync("Brand without models");
        var oldBrand = (await Brands.CreateAsync(new BrandInput { Name = "Old brand", IsDeactivated = true })).Value;
        var oldModel = (await Models.CreateAsync(new BrandModelInput { Name = "Old model", BrandId = brand, IsDeactivated = true })).Value;
        var oldType = (await FuelTypes.CreateAsync(new VehicleTypeInput { Name = "Old type" })).Value;
        await FuelTypes.UpdateAsync(oldType, new VehicleTypeInput { Name = "Old type", IsDeactivated = true, Version = 1 });
        var chart = await Brands.GetLargestAsync(1000);

        Assert.That((await Brands.GetOptionsAsync()).Select(o => o.Id), Does.Contain(brand).And.Not.Contain(oldBrand));
        Assert.That((await Brands.GetOptionsAsync(chosen: oldBrand)).Select(o => o.Id), Does.Contain(brand).And.Contain(oldBrand));
        Assert.That(await Models.GetOptionsAsync(brand), Is.Empty);
        Assert.That((await Models.GetOptionsAsync(brand, chosen: oldModel)).Select(o => o.Id), Is.EqualTo([oldModel]));
        Assert.That((await FuelTypes.GetOptionsAsync()).Select(o => o.Id), Does.Not.Contain(oldType));
        Assert.That((await FuelTypes.GetOptionsAsync(chosen: oldType)).Select(o => o.Id), Does.Contain(oldType));
        Assert.That(chart, Is.Ordered.Descending.By(nameof(BrandModelCount.ModelCount)));
        Assert.That(chart, Does.Contain(new BrandModelCount("Brand without models", 0)).And.None.Property(nameof(BrandModelCount.BrandName)).EqualTo("Old brand"));
    }

    [Test]
    public async Task A_change_leaves_a_trace_and_a_deactivation_keeps_its_first_date()
    {
        var created = Clock.GetUtcNow();
        var id = await CreateBrandAsync();

        var later = Clock.Move(TimeSpan.FromHours(3));
        var deactivated = await ChangeAsync(input => input.IsDeactivated = true);
        Clock.Move(TimeSpan.FromHours(3));
        var renamed = await ChangeAsync(input => input.Name = Unique("Renamed"));
        var active = await ChangeAsync(input => input.IsDeactivated = false);

        Assert.That((deactivated.CreatedAt, deactivated.CreatedBy), Is.EqualTo((created, UserId)));
        Assert.That((deactivated.UpdatedAt, deactivated.UpdatedBy), Is.EqualTo((later, UserId)));
        Assert.That(renamed.DeactivatedAt, Is.EqualTo(later), "a later change is not a second deactivation");
        Assert.That(active.DeactivatedAt, Is.Null);
        Assert.That(new[] { deactivated.Version, renamed.Version, active.Version }, Is.EqualTo([2, 3, 4]));

        async Task<Brand> ChangeAsync(Action<BrandInput> change)
        {
            var input = (await Brands.FindAsync(id))!;
            change(input);
            Assert.That((await Brands.UpdateAsync(id, input)).Succeeded, Is.True);
            return await Service<DbContext>().Set<Brand>().SingleAsync(b => b.Id == id);
        }
    }
}
