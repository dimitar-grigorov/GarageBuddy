using GarageBuddy.Vehicles.Catalogue;

namespace GarageBuddy.Web.Areas.Admin.Models;

public sealed record VehicleTypesViewModel(string Title, string RecordName, IReadOnlyList<VehicleTypeListItem> Types);
