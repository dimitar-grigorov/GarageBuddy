namespace GarageBuddy.Vehicles.Catalogue;

public sealed record BrandModelListItem(Guid Id, string Name, string BrandName, DateTimeOffset CreatedAt, bool IsActive);
