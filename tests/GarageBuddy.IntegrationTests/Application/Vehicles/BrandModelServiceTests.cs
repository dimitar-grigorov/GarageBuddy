using GarageBuddy.IntegrationTests.Support;

namespace GarageBuddy.IntegrationTests.Application.Vehicles;

public sealed class BrandModelServiceTests(DatabaseProvider provider) : ServiceTestBase(provider)
{
    private BrandModelService Models => GetService<BrandModelService>();

    [Test]
    public async Task CreateAsync_NameInUse_IsRefusedOnlyWithinTheSameBrand()
    {
        await CreateModelAsync(await CreateBrandAsync(), "Combo");
        var brand = await CreateBrandAsync();

        var inAnotherBrand = await Models.CreateAsync(new BrandModelInput { BrandId = brand, Name = "Combo" });
        var inTheSameBrand = await Models.CreateAsync(new BrandModelInput { BrandId = brand, Name = "Combo" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(inAnotherBrand.Succeeded, Is.True);
            Assert.That(inTheSameBrand.Errors.Single().Code, Is.EqualTo("already_exists"));
        }
    }

    // Otherwise the vehicle would be of one brand and its model of another.
    [Test]
    public async Task UpdateAsync_ModelOfAVehicle_CannotMoveToAnotherBrand()
    {
        var brand = await CreateBrandAsync();
        var model = await CreateModelAsync(brand);
        await GetService<VehicleService>().CreateAsync(new VehicleInput { CustomerId = await CreateCustomerAsync(), BrandId = brand, BrandModelId = model });
        var input = (await Models.GetForEditAsync(model))!;

        input.BrandId = await CreateBrandAsync();
        var moved = await Models.UpdateAsync(model, input);

        Assert.That(moved.Errors.Single().Code, Is.EqualTo("model_in_use"));
    }
}
