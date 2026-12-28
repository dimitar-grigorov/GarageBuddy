using GarageBuddy.Vehicles.Catalogue;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed class FuelTypeController(VehicleTypeService<FuelType> types) : VehicleTypeController<FuelType>(types, "Fuel types", "fuel type");
