using GarageBuddy.Vehicles.Catalogue;

namespace GarageBuddy.Web.Models;

public sealed record HomeViewModel(IReadOnlyList<BrandModelCount> Brands, GarageInput Garage);
