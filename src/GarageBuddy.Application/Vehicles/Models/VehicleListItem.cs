namespace GarageBuddy.Application.Vehicles.Models;

public sealed record VehicleListItem(
    Guid Id,
    string BrandName,
    string? ModelName,
    string CustomerName,
    string? VehicleIdentificationNumber,
    string? RegistrationNumber,
    DateOnly? DateOfManufacture,
    string? Description,
    bool IsActive);
