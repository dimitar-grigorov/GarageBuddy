namespace GarageBuddy.Application.Vehicles.Models;

public sealed record BrandListItem(Guid Id, string Name, DateTimeOffset CreatedAt, bool IsActive);
