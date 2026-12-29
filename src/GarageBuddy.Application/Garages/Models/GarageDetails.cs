namespace GarageBuddy.Application.Garages.Models;

/// <summary>What the public page shows about the garage.</summary>
public sealed record GarageDetails(string Name, string? Address, string? Phone, string? WorkingHours, string? Coordinates);
