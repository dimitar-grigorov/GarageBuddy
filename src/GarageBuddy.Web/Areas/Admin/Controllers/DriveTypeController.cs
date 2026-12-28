using GarageBuddy.Vehicles.Catalogue;
using DriveType = GarageBuddy.Vehicles.Catalogue.DriveType;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed class DriveTypeController(VehicleTypeService<DriveType> types) : VehicleTypeController<DriveType>(types, "Drive types", "drive type");
