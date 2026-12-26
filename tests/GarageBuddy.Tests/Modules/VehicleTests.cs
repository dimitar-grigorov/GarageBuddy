namespace GarageBuddy.Tests.Modules;

public sealed class VehicleTests(DatabaseProvider provider) : GarageTests(provider)
{
    [Test]
    public async Task Everything_entered_is_read_back()
    {
        var brand = await NewBrandAsync();
        var fuel = await UseAsync((VehicleTypeService<FuelType> t) => t.CreateAsync(new VehicleTypeInput { Name = Unique("Diesel") }));
        var input = new VehicleInput
        {
            CustomerId = await NewCustomerAsync(),
            BrandId = brand,
            BrandModelId = await NewModelAsync(brand),
            VehicleIdentificationNumber = "WVWZZZ1KZ8W000001",
            RegistrationNumber = " СВ1234АВ ",
            DateOfManufacture = new DateOnly(1998, 5, 17),
            FuelTypeId = fuel.Value,
            EngineCapacity = 1896,
            EngineHorsePower = 105,
            Description = "<b>червеният голф</b> & \"кутията\"",
        };

        var id = await UseAsync((VehicleService v) => v.CreateAsync(input));
        var saved = await UseAsync((VehicleService v) => v.FindAsync(id.Value));

        Assert.Multiple(() =>
        {
            Assert.That(saved!.CustomerId, Is.EqualTo(input.CustomerId));
            Assert.That(saved.BrandModelId, Is.EqualTo(input.BrandModelId));
            Assert.That(saved.RegistrationNumber, Is.EqualTo("СВ1234АВ"), "only the spaces around it go");
            Assert.That(saved.DateOfManufacture, Is.EqualTo(new DateOnly(1998, 5, 17)));
            Assert.That(saved.FuelTypeId, Is.EqualTo(fuel.Value));
            Assert.That(saved.GearboxTypeId, Is.Null);
            Assert.That(saved.EngineCapacity, Is.EqualTo(1896));
            Assert.That(saved.Description, Is.EqualTo(input.Description), "text is kept as written and made safe only when shown");
        });
    }

    [Test]
    public async Task A_customer_and_a_brand_are_enough_and_the_rest_comes_later()
    {
        var id = await NewVehicleAsync();
        var input = (await UseAsync((VehicleService v) => v.FindAsync(id)))!;
        input.DateOfManufacture = new DateOnly(2004, 2, 29);
        input.RegistrationNumber = "PB0001BP";

        var result = await UseAsync((VehicleService v) => v.UpdateAsync(id, input));
        var saved = await UseAsync((VehicleService v) => v.FindAsync(id));

        Assert.That(result.Succeeded, Is.True);
        Assert.That(saved!.DateOfManufacture, Is.EqualTo(new DateOnly(2004, 2, 29)));
        Assert.That(saved.RegistrationNumber, Is.EqualTo("PB0001BP"));
    }

    [Test]
    public async Task A_model_of_another_brand_is_refused()
    {
        var input = new VehicleInput
        {
            CustomerId = await NewCustomerAsync(),
            BrandId = await NewBrandAsync(),
            BrandModelId = await NewModelAsync(await NewBrandAsync()),
        };

        var result = await UseAsync((VehicleService v) => v.CreateAsync(input));

        Assert.That(result.Errors.Single().Field, Is.EqualTo(nameof(VehicleInput.BrandModelId)));
    }

    [Test]
    public async Task Each_wrong_choice_is_reported_at_its_own_field()
    {
        var nothing = Guid.CreateVersion7();
        var input = new VehicleInput { CustomerId = nothing, BrandId = nothing, FuelTypeId = nothing, GearboxTypeId = nothing, DriveTypeId = nothing };

        var result = await UseAsync((VehicleService v) => v.CreateAsync(input));

        Assert.That(result.Errors.Select(e => e.Field), Is.EquivalentTo(new[]
        {
            nameof(input.CustomerId), nameof(input.BrandId), nameof(input.FuelTypeId), nameof(input.GearboxTypeId), nameof(input.DriveTypeId),
        }));
    }

    [Test]
    public async Task The_rules_hold_without_a_form_too()
    {
        var result = await UseAsync((VehicleService v) => v.CreateAsync(new VehicleInput { VehicleIdentificationNumber = "123" }));

        Assert.That(result.Errors.Select(e => e.Field), Is.EquivalentTo(new[]
        {
            nameof(VehicleInput.CustomerId), nameof(VehicleInput.BrandId), nameof(VehicleInput.VehicleIdentificationNumber),
        }));
    }

    [Test]
    public async Task A_car_cannot_be_older_than_cars()
    {
        var input = new VehicleInput { CustomerId = await NewCustomerAsync(), BrandId = await NewBrandAsync(), DateOfManufacture = new DateOnly(1700, 1, 1) };

        var result = await UseAsync((VehicleService v) => v.CreateAsync(input));

        Assert.That(result.Errors.Single().Field, Is.EqualTo(nameof(VehicleInput.DateOfManufacture)));
    }

    [Test]
    public async Task The_second_of_two_parallel_edits_is_refused_and_loses_nothing()
    {
        var id = await NewVehicleAsync();
        var first = (await UseAsync((VehicleService v) => v.FindAsync(id)))!;
        var second = (await UseAsync((VehicleService v) => v.FindAsync(id)))!;
        first.Description = "first";
        second.Description = "second";

        var saved = await UseAsync((VehicleService v) => v.UpdateAsync(id, first));
        var refused = await UseAsync((VehicleService v) => v.UpdateAsync(id, second));

        Assert.That(saved.Succeeded, Is.True);
        Assert.That(refused.Errors.Single().Code, Is.EqualTo("changed_meanwhile"));
        Assert.That((await UseAsync((VehicleService v) => v.FindAsync(id)))!.Description, Is.EqualTo("first"));
    }

    [Test]
    public async Task A_change_in_what_belongs_to_a_record_counts_as_a_change_of_the_record()
    {
        // As with the lines of a repair: only a line is edited, and still two people must not overwrite each other.
        var customer = await NewCustomerAsync();
        var vehicle = await NewVehicleAsync(customer);

        Assert.That((await EditVehicleAsync("first")).Succeeded, Is.True);
        Assert.That((await EditVehicleAsync("second")).Errors.Single().Code, Is.EqualTo("changed_meanwhile"));
        Assert.That((await UseAsync((VehicleService v) => v.FindAsync(vehicle)))!.Description, Is.EqualTo("first"));

        Task<Result> EditVehicleAsync(string description) => UseAsync(async (DbContext db) =>
        {
            var owner = await db.Set<Customer>().SingleAsync(c => c.Id == customer);
            (await db.Set<Vehicle>().SingleAsync(v => v.Id == vehicle)).Description = description;
            return await db.SaveChangesAsync(owner, readVersion: 1, CancellationToken.None);
        });
    }

    [Test]
    public async Task The_vehicles_of_a_deactivated_customer_stay_visible()
    {
        var customer = await NewCustomerAsync("Някой, който се отказа");
        var vehicle = await NewVehicleAsync(customer);
        await UseAsync((CustomerService c) => c.UpdateAsync(customer, new CustomerInput { Name = "Някой, който се отказа", IsDeactivated = true, Version = 1 }));

        var vehicles = await UseAsync((VehicleService v) => v.ListAsync());
        var offered = await UseAsync((CustomerService c) => c.OptionsAsync());
        var offeredForThisVehicle = await UseAsync((CustomerService c) => c.OptionsAsync(customer));

        Assert.That(vehicles.Select(v => v.Id), Does.Contain(vehicle));
        Assert.That(offered.Select(o => o.Id), Does.Not.Contain(customer));
        Assert.That(offeredForThisVehicle.Select(o => o.Id), Does.Contain(customer));
    }

    [Test]
    public async Task A_customer_with_a_vehicle_cannot_be_erased_from_the_database()
    {
        var customer = await NewCustomerAsync();
        await NewVehicleAsync(customer);

        Assert.That(
            () => UseAsync((DbContext db) => db.Set<Customer>().Where(c => c.Id == customer).ExecuteDeleteAsync()),
            Throws.InstanceOf<System.Data.Common.DbException>());
    }

    private async Task<Guid> NewVehicleAsync(Guid? customer = null)
    {
        var input = new VehicleInput { CustomerId = customer ?? await NewCustomerAsync(), BrandId = await NewBrandAsync() };
        return (await UseAsync((VehicleService v) => v.CreateAsync(input))).Value;
    }
}
