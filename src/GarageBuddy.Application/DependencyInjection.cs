using GarageBuddy.Application.Customers.Services;
using GarageBuddy.Application.Garages.Services;
using GarageBuddy.Application.Vehicles.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GarageBuddy.Application;

public static class DependencyInjection
{
    /// <summary>The services of all areas. A new one is added here.</summary>
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddScoped<GarageService>();
        builder.Services.AddScoped<CustomerService>();
        builder.Services.AddScoped<VehicleService>();
        builder.Services.AddScoped<BrandService>();
        builder.Services.AddScoped<BrandModelService>();
        builder.Services.AddScoped(typeof(NamedEntityService<>));
    }
}
