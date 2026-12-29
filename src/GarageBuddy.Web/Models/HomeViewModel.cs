using GarageBuddy.Application.Garages.Models;
using GarageBuddy.Application.Vehicles.Models;

namespace GarageBuddy.Web.Models;

public sealed record HomeViewModel(IReadOnlyList<BrandWithModelCount> Brands, GarageDetails? Garage);
