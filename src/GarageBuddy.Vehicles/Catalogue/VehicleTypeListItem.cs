namespace GarageBuddy.Vehicles.Catalogue;

public sealed record VehicleTypeListItem(Guid Id, string Name, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt, DateTimeOffset? DeactivatedAt);
