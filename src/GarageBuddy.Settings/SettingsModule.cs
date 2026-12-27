using Microsoft.Extensions.DependencyInjection;

namespace GarageBuddy.Settings;

public static class SettingsModule
{
    public static IServiceCollection AddSettings(this IServiceCollection services) => services.AddScoped<GarageService>();
}
