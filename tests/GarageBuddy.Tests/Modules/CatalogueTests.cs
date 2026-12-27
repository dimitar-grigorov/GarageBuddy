namespace GarageBuddy.Tests.Modules;

public sealed class CatalogueTests(DatabaseProvider provider) : GarageTests(provider)
{
    [TestCase("Moskvitch Test", "MOSKVITCH test")]
    [TestCase("Москвич Тест", "москвич ТЕСТ")]
    public async Task The_same_name_with_other_letter_case_is_the_same_brand(string name, string again)
    {
        await NewBrandAsync(name);

        var result = await UseAsync((BrandService b) => b.CreateAsync(new BrandInput { Name = again }));

        Assert.That(result.Errors.Single().Code, Is.EqualTo("already_exists"));
        Assert.That(
            () => UseAsync(async (DbContext db) =>
            {
                // Two people at the same moment pass the check above, so the database has to refuse it too.
                db.Add(new Brand { Name = again });
                await db.SaveChangesAsync();
            }),
            Throws.InstanceOf<DbUpdateException>());
    }

    [Test]
    public async Task Searching_ignores_letter_case_and_takes_signs_literally()
    {
        await NewBrandAsync("Шкода 100% Електрик");
        await NewBrandAsync("Шкода 100 Електрик");

        Assert.That(await SearchAsync("шкода 100"), Has.Count.EqualTo(2));
        Assert.That(await SearchAsync("ШКОДА 100%"), Has.Count.EqualTo(1));
        Assert.That(await SearchAsync("_кода"), Is.Empty);

        async Task<IReadOnlyList<BrandListItem>> SearchAsync(string text) =>
            (await UseAsync((BrandService b) => b.ListAsync(new PageRequest(0, 10, text)))).Items;
    }

    [Test]
    public async Task A_page_knows_how_many_there_are_and_cannot_be_endless()
    {
        var brand = await NewBrandAsync();
        for (var i = 0; i < 5; i++)
        {
            await NewModelAsync(brand, $"Paged {i}");
        }

        var page = await UseAsync((BrandModelService m) => m.ListAsync(new PageRequest(2, 2), brand));

        Assert.That(page.Total, Is.EqualTo(5));
        Assert.That(page.Items.Select(m => m.Name), Is.EqualTo(new[] { "Paged 2", "Paged 3" }));
        Assert.That(new PageRequest(-5, int.MaxValue), Has.Property(nameof(PageRequest.Take)).EqualTo(PageRequest.MaxTake).And.Property(nameof(PageRequest.Skip)).EqualTo(0));
    }

    [Test]
    public async Task Two_brands_may_have_models_with_one_name()
    {
        await NewModelAsync(await NewBrandAsync(), "Combo");
        var brand = await NewBrandAsync();

        var first = await UseAsync((BrandModelService m) => m.CreateAsync(new BrandModelInput { BrandId = brand, Name = "Combo" }));
        var second = await UseAsync((BrandModelService m) => m.CreateAsync(new BrandModelInput { BrandId = brand, Name = "COMBO" }));

        Assert.That(first.Succeeded, Is.True);
        Assert.That(second.Succeeded, Is.False);
    }

    [Test]
    public async Task A_model_in_use_stays_with_its_brand()
    {
        var brand = await NewBrandAsync();
        var model = await NewModelAsync(brand);
        await UseAsync(async (VehicleService v) =>
            await v.CreateAsync(new VehicleInput { CustomerId = await NewCustomerAsync(), BrandId = brand, BrandModelId = model }));

        var input = (await UseAsync((BrandModelService m) => m.FindAsync(model)))!;
        input.BrandId = await NewBrandAsync();
        var result = await UseAsync((BrandModelService m) => m.UpdateAsync(model, input));

        Assert.That(result.Errors.Single().Code, Is.EqualTo("model_in_use"));
    }

    [Test]
    public async Task Fuel_gearbox_and_drive_types_are_separate_lists()
    {
        var name = Unique("Same");

        Assert.That((await UseAsync((VehicleTypeService<FuelType> t) => t.CreateAsync(new VehicleTypeInput { Name = name }))).Succeeded, Is.True);
        Assert.That((await UseAsync((VehicleTypeService<GearboxType> t) => t.CreateAsync(new VehicleTypeInput { Name = name }))).Succeeded, Is.True);
        Assert.That((await UseAsync((VehicleTypeService<Vehicles.DriveType> t) => t.CreateAsync(new VehicleTypeInput { Name = name }))).Succeeded, Is.True);
        Assert.That((await UseAsync((VehicleTypeService<FuelType> t) => t.CreateAsync(new VehicleTypeInput { Name = name.ToUpperInvariant() }))).Succeeded, Is.False);
    }

    [Test]
    public async Task A_change_leaves_a_trace_and_a_deactivation_keeps_its_first_date()
    {
        var created = Clock.GetUtcNow();
        var id = await NewBrandAsync();

        var later = Clock.Move(TimeSpan.FromHours(3));
        await SaveAsync(deactivated: true);
        var deactivated = await ReadAsync();
        Clock.Move(TimeSpan.FromHours(3));
        await SaveAsync(deactivated: true, name: Unique("Renamed"));
        var renamed = await ReadAsync();
        await SaveAsync(deactivated: false);
        var active = await ReadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(deactivated.CreatedAt, Is.EqualTo(created));
            Assert.That(deactivated.CreatedBy, Is.EqualTo(UserId));
            Assert.That(deactivated.UpdatedAt, Is.EqualTo(later));
            Assert.That(deactivated.UpdatedBy, Is.EqualTo(UserId));
            Assert.That(renamed.DeactivatedAt, Is.EqualTo(later), "a later change is not a second deactivation");
            Assert.That(active.DeactivatedAt, Is.Null);
            Assert.That(new[] { deactivated.Version, renamed.Version, active.Version }, Is.EqualTo(new[] { 2, 3, 4 }));
        });

        async Task SaveAsync(bool deactivated, string? name = null)
        {
            var input = (await UseAsync((BrandService b) => b.FindAsync(id)))!;
            input.IsDeactivated = deactivated;
            input.Name = name ?? input.Name;
            Assert.That((await UseAsync((BrandService b) => b.UpdateAsync(id, input))).Succeeded, Is.True);
        }

        Task<Brand> ReadAsync() => UseAsync((DbContext db) => db.Set<Brand>().AsNoTracking().SingleAsync(b => b.Id == id));
    }
}
