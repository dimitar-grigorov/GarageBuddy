using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Tests.Support;
using GarageBuddy.Vehicles.Customers;

namespace GarageBuddy.Tests.Modules;

public sealed class VehicleTests(DatabaseProvider provider) : GarageTestBase(provider)
{
    private CustomerService Customers => Service<CustomerService>();

    private VehicleService Vehicles => Service<VehicleService>();

    [Test]
    public async Task Everything_entered_is_read_back()
    {
        var entered = await Samples.SaveAsync(Service<IServiceProvider>());

        AssertSame(await Customers.FindAsync(entered.CustomerId), entered.Customer);
        AssertSame(await Vehicles.FindAsync(entered.VehicleId), entered.Vehicle);

        var customer = (await Customers.ListAsync()).Single(c => c.Id == entered.CustomerId);
        var vehicle = (await Vehicles.ListAsync()).Single(v => v.Id == entered.VehicleId);
        var choice = (await Customers.GetOptionsAsync(chosen: entered.CustomerId)).Single(o => o.Id == entered.CustomerId);

        Assert.That((customer.UserName, customer.IsActive), Is.EqualTo(("petya@example.com", false)));
        Assert.That((vehicle.BrandName, vehicle.ModelName, vehicle.CustomerName, vehicle.IsActive), Is.EqualTo(("Škoda", "Octavia", customer.Name, false)));
        Assert.That(choice.Text, Is.EqualTo($"{customer.Name} (0899 000 000)"), "the phone tells two people with one name apart");
    }

    [Test]
    public async Task A_customer_and_a_brand_are_enough_and_the_rest_comes_later()
    {
        var id = await CreateVehicleAsync();
        var input = (await Vehicles.FindAsync(id))!;
        input.DateOfManufacture = new DateOnly(2004, 2, 29);
        input.RegistrationNumber = " PB0001BP ";
        input.Description = " ";

        var result = await Vehicles.UpdateAsync(id, input);
        var saved = (await Vehicles.FindAsync(id))!;

        Assert.That(result.Succeeded, Is.True);
        Assert.That(saved.DateOfManufacture, Is.EqualTo(new DateOnly(2004, 2, 29)));
        Assert.That(saved.RegistrationNumber, Is.EqualTo("PB0001BP"), "without the spaces around it");
        Assert.That(saved.Description, Is.Null);
    }

    [Test]
    public async Task Each_wrong_choice_is_reported_at_its_own_field()
    {
        var nothing = Guid.CreateVersion7();
        var modelOfAnother = await CreateModelAsync(await CreateBrandAsync());

        var unknown = await Vehicles.CreateAsync(new VehicleInput { CustomerId = nothing, BrandId = nothing, FuelTypeId = nothing, GearboxTypeId = nothing, DriveTypeId = nothing });
        var mixed = await Vehicles.CreateAsync(new VehicleInput { CustomerId = await CreateCustomerAsync(), BrandId = await CreateBrandAsync(), BrandModelId = modelOfAnother });
        var customer = await Customers.CreateAsync(new CustomerInput { Name = "Иван Петров", UserId = nothing });

        Assert.That(unknown.Errors.Select(e => e.Field), Is.EquivalentTo(
        [
            nameof(VehicleInput.CustomerId), nameof(VehicleInput.BrandId), nameof(VehicleInput.FuelTypeId), nameof(VehicleInput.GearboxTypeId), nameof(VehicleInput.DriveTypeId),
        ]));
        Assert.That(mixed.Errors.Single().Field, Is.EqualTo(nameof(VehicleInput.BrandModelId)));
        Assert.That(customer.Errors.Single().Field, Is.EqualTo(nameof(CustomerInput.UserId)));
    }

    [Test]
    public async Task The_rules_hold_without_a_form_too()
    {
        var result = await Vehicles.CreateAsync(new VehicleInput { VehicleIdentificationNumber = "123" });

        Assert.That(result.Errors.Select(e => e.Field), Is.EquivalentTo(
        [
            nameof(VehicleInput.CustomerId), nameof(VehicleInput.BrandId), nameof(VehicleInput.VehicleIdentificationNumber),
        ]));
    }

    [Test]
    public async Task The_second_of_two_parallel_edits_is_refused_and_loses_nothing()
    {
        var id = await CreateVehicleAsync();
        var first = (await Vehicles.FindAsync(id))!;
        var second = (await Vehicles.FindAsync(id))!;
        first.Description = "first";
        second.Description = "second";

        var saved = await Vehicles.UpdateAsync(id, first);
        var refused = await Vehicles.UpdateAsync(id, second);

        Assert.That(saved.Succeeded, Is.True);
        Assert.That(refused.Errors.Single().Code, Is.EqualTo("changed_meanwhile"));
        Assert.That((await Vehicles.FindAsync(id))!.Description, Is.EqualTo("first"));
    }

    [Test]
    public async Task A_change_in_what_belongs_to_a_record_counts_as_a_change_of_the_record()
    {
        // As with the lines of a repair: only a line is edited, and still two people must not overwrite each other.
        var customer = await CreateCustomerAsync();
        var vehicle = await CreateVehicleAsync(customer);

        var saved = await EditVehicleAsync("first");
        var refused = await EditVehicleAsync("second");

        Assert.That(saved.Succeeded, Is.True);
        Assert.That(refused.Errors.Single().Code, Is.EqualTo("changed_meanwhile"));
        Assert.That((await Vehicles.FindAsync(vehicle))!.Description, Is.EqualTo("first"));

        async Task<Result> EditVehicleAsync(string description)
        {
            var db = Service<DbContext>();
            var owner = await db.Set<Customer>().SingleAsync(c => c.Id == customer);
            (await db.Set<Vehicle>().SingleAsync(v => v.Id == vehicle)).Description = description;
            return await db.SaveIfUnchangedAsync(owner, readVersion: 1, CancellationToken.None);
        }
    }

    [Test]
    public async Task The_vehicles_of_a_deactivated_customer_stay_visible()
    {
        var customer = await CreateCustomerAsync("Някой, който се отказа");
        var vehicle = await CreateVehicleAsync(customer);
        await Customers.UpdateAsync(customer, new CustomerInput { Name = "Някой, който се отказа", IsDeactivated = true, Version = 1 });

        Assert.That((await Vehicles.ListAsync()).Select(v => v.Id), Does.Contain(vehicle));
        Assert.That((await Customers.GetOptionsAsync()).Select(o => o.Id), Does.Not.Contain(customer));
        Assert.That(await Customers.GetOptionsAsync(chosen: customer), Does.Contain(new Option(customer, "Някой, който се отказа")));
    }

    private async Task<Guid> CreateVehicleAsync(Guid? customer = null)
    {
        var input = new VehicleInput { CustomerId = customer ?? await CreateCustomerAsync(), BrandId = await CreateBrandAsync() };
        return (await Vehicles.CreateAsync(input)).Value;
    }
}
