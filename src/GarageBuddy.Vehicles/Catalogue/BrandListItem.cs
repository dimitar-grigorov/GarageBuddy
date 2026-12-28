namespace GarageBuddy.Vehicles.Catalogue;

public sealed record BrandListItem(Guid Id, string Name, DateTimeOffset CreatedAt, bool IsActive);
