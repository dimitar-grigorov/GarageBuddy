namespace GarageBuddy.Vehicles.Customers;

public sealed record CustomerListItem(
    Guid Id, string Name, string? Address, string? Email, string? Phone, string? CompanyName, string? ImageUrl, string? Description, string? UserName, bool IsActive);
