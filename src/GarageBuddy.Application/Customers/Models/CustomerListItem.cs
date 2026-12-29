namespace GarageBuddy.Application.Customers.Models;

public sealed record CustomerListItem(
    Guid Id,
    string Name,
    string? Address,
    string? Email,
    string? Phone,
    string? CompanyName,
    string? ImageUrl,
    string? Description,
    string? AccountEmail,
    bool IsActive);
