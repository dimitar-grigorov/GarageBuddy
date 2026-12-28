namespace GarageBuddy.Vehicles;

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
