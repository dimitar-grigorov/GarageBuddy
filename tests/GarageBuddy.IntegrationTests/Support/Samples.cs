using GarageBuddy.Application.Garages.Models;
using GarageBuddy.Domain.Vehicles;

namespace GarageBuddy.IntegrationTests.Support;

/// <summary>Records with every field filled in, for the tests that check that nothing entered is lost. A new field or kind of record is added here.</summary>
internal sealed record Samples(Guid CustomerId, CustomerInput Customer, Guid VehicleId, VehicleInput Vehicle)
{
    public static GarageInput Garage => new()
    {
        Name = "Сервиз \"При Пешо\" & синове",
        Address = "ул. Шипка 6, София",
        Email = "garage@example.com",
        Phone = "02 000 0000",
        ImageUrl = "https://example.com/garage.jpg",
        WorkingHours = "9:00 - 18:00",
        Description = "Вход откъм двора",
        Coordinates = "42.6977, 23.3219",
    };

    /// <summary>One record of each kind. All are deactivated: that is a field too, and what was chosen before has to stay in the form.</summary>
    public static async Task<Samples> SaveAsync(IServiceProvider services)
    {
        var user = await Get<UserService>().CreateAsync(new UserInput { Email = "petya@example.com", Password = "lipa kamion reka 7", Roles = [Roles.Customer], IsDeactivated = true });
        var brand = await Get<BrandService>().CreateAsync(new BrandInput { Name = "Škoda", IsDeactivated = true });
        var model = await Get<BrandModelService>().CreateAsync(new BrandModelInput { Name = "Octavia", BrandId = brand.Value, IsDeactivated = true });
        var fuel = await Get<NamedEntityService<FuelType>>().CreateAsync(new NamedEntityInput { Name = "Дизел", IsDeactivated = true });
        var gearbox = await Get<NamedEntityService<GearboxType>>().CreateAsync(new NamedEntityInput { Name = "Ръчна", IsDeactivated = true });
        var drivetrain = await Get<NamedEntityService<DrivetrainType>>().CreateAsync(new NamedEntityInput { Name = "Предно", IsDeactivated = true });

        var customer = new CustomerInput
        {
            Name = "Петя <script>alert(1)</script> & \"синове\"",
            Address = "ул. Шипка 8",
            Email = "petya@example.com",
            Phone = "0899 000 000",
            CompanyName = "Петя ЕООД",
            ImageUrl = "https://example.com/petya.jpg",
            Description = "Плаща навреме",
            UserId = user.Value,
            IsDeactivated = true,
        };
        var customerId = await Get<CustomerService>().CreateAsync(customer);
        var vehicle = new VehicleInput
        {
            CustomerId = customerId.Value,
            BrandId = brand.Value,
            BrandModelId = model.Value,
            VehicleIdentificationNumber = "WVWZZZ1KZ8W000001",
            RegistrationNumber = "СВ1234АВ",
            DateOfManufacture = new DateOnly(1998, 5, 17),
            FuelTypeId = fuel.Value,
            GearboxTypeId = gearbox.Value,
            DrivetrainTypeId = drivetrain.Value,
            EngineCapacity = 1896,
            EngineHorsepower = 105,
            Description = "<b>Червеният голф</b> & \"кутията\"",
            IsDeactivated = true,
        };
        var vehicleId = await Get<VehicleService>().CreateAsync(vehicle);

        return new Samples(customerId.Value, customer, vehicleId.Value, vehicle);

        T Get<T>()
            where T : notnull => services.GetRequiredService<T>();
    }
}
