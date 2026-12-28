using GarageBuddy.Vehicles.Catalogue;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed class GearboxTypeController(VehicleTypeService<GearboxType> types) : VehicleTypeController<GearboxType>(types, "Gearbox types", "gearbox type");
