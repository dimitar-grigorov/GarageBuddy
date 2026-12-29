using GarageBuddy.IntegrationTests.Support;

namespace GarageBuddy.IntegrationTests.Application.Vehicles;

public sealed class VehicleServiceTests(DatabaseProvider provider) : ServiceTestBase(provider)
{
    private VehicleService Vehicles => GetService<VehicleService>();

    [Test]
    public async Task CreateAsync_EveryFieldFilledIn_SavesAllOfThem()
    {
        var samples = await Samples.SaveAsync(GetService<IServiceProvider>());

        AssertAllFieldsSaved(await Vehicles.GetForEditAsync(samples.VehicleId), samples.Vehicle);

        var row = (await Vehicles.ListAsync()).Single(v => v.Id == samples.VehicleId);
        Assert.That((row.BrandName, row.ModelName, row.CustomerName), Is.EqualTo(("Škoda", "Octavia", samples.Customer.Name)), "in the list too, although the customer is deactivated");
    }

    [Test]
    public async Task CreateAsync_InputWithoutAForm_IsValidatedToo()
    {
        var result = await Vehicles.CreateAsync(new VehicleInput { VehicleIdentificationNumber = "123" });

        Assert.That(
            result.Errors.Select(e => e.Field),
            Is.EquivalentTo([nameof(VehicleInput.CustomerId), nameof(VehicleInput.BrandId), nameof(VehicleInput.VehicleIdentificationNumber)]));
    }

    [Test]
    public async Task CreateAsync_ModelOfAnotherBrand_ReturnsErrorForTheModel()
    {
        var modelOfAnotherBrand = await CreateModelAsync(await CreateBrandAsync());

        var result = await Vehicles.CreateAsync(new VehicleInput { CustomerId = await CreateCustomerAsync(), BrandId = await CreateBrandAsync(), BrandModelId = modelOfAnotherBrand });

        Assert.That(result.Errors.Single().Field, Is.EqualTo(nameof(VehicleInput.BrandModelId)));
    }

    [Test]
    public async Task UpdateAsync_ChangedBySomeoneElseMeanwhile_IsRefusedAndKeepsTheirChange()
    {
        var id = (await Vehicles.CreateAsync(new VehicleInput { CustomerId = await CreateCustomerAsync(), BrandId = await CreateBrandAsync() })).Value;
        var first = (await Vehicles.GetForEditAsync(id))!;
        var second = (await Vehicles.GetForEditAsync(id))!;
        first.Description = "first";
        second.Description = "second";

        var saved = await Vehicles.UpdateAsync(id, first);
        var refused = await Vehicles.UpdateAsync(id, second);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.Succeeded, Is.True);
            Assert.That(refused.Errors.Single().Code, Is.EqualTo("changed_meanwhile"));
            Assert.That((await Vehicles.GetForEditAsync(id))!.Description, Is.EqualTo("first"));
        }
    }
}
