namespace GarageBuddy.Application.Vehicles.Models;

public sealed record NamedEntityListItem(Guid Id, string Name, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt, DateTimeOffset? DeactivatedAt);
