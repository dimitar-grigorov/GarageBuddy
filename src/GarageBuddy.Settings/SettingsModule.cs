using Microsoft.Extensions.DependencyInjection;

namespace GarageBuddy.Settings;

/// <summary>The details of the garage. Later also what it can set for itself.</summary>
public static class SettingsModule
{
    public static IServiceCollection AddSettings(this IServiceCollection services) => services.AddScoped<GarageService>();
}
