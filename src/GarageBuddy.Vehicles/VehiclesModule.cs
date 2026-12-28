using GarageBuddy.Vehicles.Catalogue;
using GarageBuddy.Vehicles.Customers;
using Microsoft.Extensions.DependencyInjection;

namespace GarageBuddy.Vehicles;

/// <summary>Customers, their vehicles and the catalogue of brands and models.</summary>
public static class VehiclesModule
{
    internal const string Schema = "Vehicles";

    public static IServiceCollection AddVehicles(this IServiceCollection services)
    {
        return services
            .AddScoped<CustomerService>()
            .AddScoped<VehicleService>()
            .AddScoped<BrandService>()
            .AddScoped<BrandModelService>()
            .AddScoped(typeof(VehicleTypeService<>))
            .AddScoped<CatalogueSeed>();
    }
}
