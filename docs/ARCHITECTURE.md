# How GarageBuddy is built

One program, one database, one garage. GarageBuddy is an ASP.NET Core MVC application: the server makes finished pages (HTML) and the browser shows them.
There is no API yet. When a mobile application needs one, it is a few more controllers over the same services.

This document says how the program is divided and why. How to build, test and release it is in [Contributing](../.github/CONTRIBUTING.md).

## Projects

The code is divided into layers. An arrow means "knows about", and the compiler refuses the opposite direction.

```mermaid
flowchart TD
    Web --> PostgreSql[Migrations.PostgreSql] & SqlServer[Migrations.SqlServer]
    Web --> Infrastructure & Application
    PostgreSql --> Infrastructure
    SqlServer --> Infrastructure
    Infrastructure --> Application
    Application --> Domain
```

| Project | What it is for |
| --- | --- |
| `GarageBuddy.Domain` | What is stored. Here are the entities, such as `Vehicle`: classes that have a table in the database. No library is used |
| `GarageBuddy.Application` | What can be done with it: the services with the rules, and the shapes of data that go in and out of them |
| `GarageBuddy.Infrastructure` | The outside world: the database, accounts, mail, files, backups and the setup of a new garage |
| `GarageBuddy.Migrations.PostgreSql`, `GarageBuddy.Migrations.SqlServer` | The steps that create and change the tables, for each kind of server |
| `GarageBuddy.Web` | The pages, the commands and the start of the program |

Only `Web` can be started. The others are class libraries, and each becomes a `.dll` file beside it.

## What is in a layer

`Domain` and `Application` have the same folders, one for each area of the garage: `Vehicles` with their brands, models and types, `Customers`, and `Garages` for the
details of the garage itself. `Common` is what all areas share. This is where everything about the vehicles is:

```
src/
  GarageBuddy.Domain/
    Vehicles/                    entities: Vehicle, Brand, BrandModel, FuelType, GearboxType, DrivetrainType
  GarageBuddy.Application/
    Vehicles/
      Models/                    what a form sends (VehicleInput) and what a list shows (VehicleListItem)
      Services/                  what can be done: VehicleService, BrandService, BrandModelService, NamedEntityService
  GarageBuddy.Infrastructure/
    Data/Configurations/         the table of each entity: VehicleConfiguration, BrandConfiguration and so on
  GarageBuddy.Web/
    Areas/Admin/Controllers/     what answers the browser: VehicleController, BrandController and so on
    Areas/Admin/Views/Vehicle/   the pages: Index is the list, Create and Edit the forms, _FormFieldsPartial the fields of both
```

So an entity in `Domain` has a table, and a class in a folder `Models` never does.

The other folders of `Infrastructure`:

| Folder | What is in it |
| --- | --- |
| `Data` | `GarageDbContext`, which is the whole database for Entity Framework, the library that turns C# into SQL. In `Configurations` are the tables, in `Conventions` what is the same for all of them, in `Connection` how both kinds of servers are reached, in `Interceptors` what happens on every save, in `Seeding` the data that a new garage starts with |
| `Identity` | Users, roles, login and passwords. `User` and `Role`, in `Entities`, are the only entities outside `Domain`, because they come from ASP.NET Core Identity, the library of Microsoft for accounts |
| `Mail` | Sending through a mail server |
| `Files` | The folder `data`, where the program keeps its settings and keys |
| `Backup` | Making, checking and restoring backups |
| `Setup` | What happens to the database before the site opens, and how a new garage is made |

And of `Web`:

| Folder | What is in it |
| --- | --- |
| `Areas/Admin` | The pages for the people who work in the garage |
| `Areas/Setup` | The first setup: its pages, and `SetupApp`, the small application that shows them |
| `Controllers`, `Models`, `Views` | The public page, the login and one's own account, and the layouts that all pages share |
| `Commands` | What the program does from the command line: `backup`, `restore`, `migrate` and the others |
| `Infrastructure` | The extension methods with which `Program.cs` puts the site together: settings, security headers, proxies, limits, error pages. Also `DatabaseStartup`, which comes before the site |
| `Services` | The link for a new password and the mail with it |
| `wwwroot` | Styles, scripts and pictures, sent to the browser as they are |

`Application`, `Infrastructure` and `Web` each have a `DependencyInjection.cs` in their root folder, where their services are registered. `Program.cs` calls the three,
and `SiteServices.cs` calls the same three for the start and for the commands.

In `Web` the word "area" is a term of ASP.NET Core and means a part of the site with its own controllers and pages.

## Why it is divided so

- This is a common division, usually called Clean Architecture. A C# developer who has seen it once knows where to look.
- The first two questions about unknown code have one answer each: what is stored is in `Domain`, which rule applies is in `Application`.
- The services know neither the pages, nor the kind of database, nor the mail server. Tests call them directly, and so can another kind of client.
- The price is that one new field touches four projects, and both projects with migrations. The compiler guards the borders between the layers but not those between
  the areas. That `Customers` does not use `Vehicles` is seen only by a test.

`ArchitectureTests.cs` checks what the compiler cannot. An entity is in `Domain` and has a table, an area has the same name in both projects and uses only the areas that the
test allows it, a controller asks a service and never the database, and a page never gets an entity. When a test there fails, its message says where the class belongs.

Some usual parts of this division are left out, because here they would only add files. There are no repositories, because the services use Entity Framework directly and it already
is one. There is no mediator between the controllers and the services. An interface is written only where there really are two sides. There are four,
declared in `Application` and answered in `Infrastructure`. The services in `Application` ask for `IGarageDbContext` and `IIdentityService`, the outer layers ask for
`ICurrentUser` and `IMailSender`.

## How a change travels

Somebody edits a vehicle and clicks "Save":

1. ASP.NET Core puts the fields of the form in a `VehicleInput` and checks the rules that are written on it as attributes, such as `[Required]`.
   The spaces around a text are dropped there, so what is checked is what is saved.
2. `VehicleController.Edit` calls `VehicleService.UpdateAsync`. The controller only decides which page comes next.
3. The service reads the vehicle. In `ValidateAsync` it checks the same attributes again, because not every caller is a form, and then the rules that need the database.
   `Apply` copies the fields to the entity.
4. `SaveIfUnchangedAsync` saves only if nobody else has changed the vehicle in the meantime. For the services in `Application` this method of `GarageDbContext` is
   the only place where an exception of the database becomes an answer, so they have no `try`. On the way `AuditInterceptor`, which Entity Framework calls before every save,
   writes who did it and when.
5. The answer is a `Result`. An expected failure is in it as an `Error` with a fixed code, a message and the name of the field, and the page shows it next to that field.
   When the vehicle itself does not exist, the answer is "404 Not Found". Exceptions are only for what nobody expects.

## Where a new thing goes

**A new field**, for example the colour of a vehicle:

1. `Vehicle.cs` in `Domain`: the property, and a constant for its maximum length.
2. `VehicleConfiguration.cs` in `Infrastructure`: that length for the table.
3. `VehicleInput.cs` in `Application`, and `VehicleListItem.cs` if the list shows it.
4. `VehicleService.cs`: reading it in `GetForEditAsync`, writing it in `Apply`, and in `ListAsync` for the list.
5. `_FormFieldsPartial.cshtml` in `Web`, or `Create.cshtml` and `Edit.cshtml` where the form is short, and `Index.cshtml` for the list.
6. A [migration](../.github/CONTRIBUTING.md#migrations) for both servers.
7. A value in `Samples.cs` in the tests, which then check by themselves that nothing entered is lost.

**A new list of names** to choose from, as the fuel types are:

1. A class of one line in `Domain/Vehicles` that inherits `NamedEntity`.
2. A `DbSet` for it, which is how Entity Framework calls a table, in `IGarageDbContext.cs` and in `GarageDbContext.cs`.
3. A configuration, after `FuelTypeConfiguration.cs`.
4. A controller and three short pages, after `FuelTypeController.cs` and `Views/FuelType`, and a line in the menu, `_SidebarPartial.cshtml`. The service is ready.
5. A migration for both servers, a value in `Samples.cs`, and the controller in the list of the manager in `AuthorizationTests.cs`.

**A new area**, for example repairs:

1. A folder `Repairs` in `Domain` with the entities.
2. A folder `Repairs` in `Application` with `Models` and `Services`. The service is registered in `DependencyInjection.cs` there: a controller names it in its
   constructor, and ASP.NET Core creates it and hands it over.
3. A `DbSet` for each entity in `IGarageDbContext.cs` and in `GarageDbContext.cs` and a configuration for each.
4. A migration for both servers.
5. In `Web/Areas/Admin` a controller and a folder with pages, the new namespace in `_ViewImports.cshtml`, and a line in the menu.
   `Views/Customer` shows how a list and a form are written.
6. Tests of the service and values in `Samples.cs`. A namespace used in several test files goes to `GlobalUsings.cs` of that test project, the area to `ArchitectureTests.cs`, which says what it may use,
   and the controller to the roles in `AuthorizationTests.cs` that may open it.

An area is worth a folder of its own when it can be explained in one sentence without the word "and".

**The rest:**

| New | Where |
| --- | --- |
| A page | A method in a controller and a `.cshtml` file with its name. A controller in `Areas/Admin` inherits `AdminControllerBase`, which lets in everybody who works in the garage. `[Authorize(Policies.ManageGarage)]` narrows it. `[AllowAnonymous]` opens a page to all, and `AuthorizationTests.cs` has to name it |
| A setting | A property in one of the `*Settings` classes. Its check is an attribute on it, such as `[Range]`. A rule over two settings is a `Validate` where the class is registered, in `DependencyInjection.cs` of its project. Describe it in [Configuration](CONFIGURATION.md) |
| A command | A class in `Web/Commands`, and a line for it in `CommandLine.cs` and in the help there |
| Work in the background | A `BackgroundService`, a class that ASP.NET Core starts and stops together with the program, after `PasswordResetWorker`. It is registered in `DependencyInjection.cs` of `Web` |
| A service from outside, such as SMS | An interface in `Application/Common/Interfaces` and its class in a folder of `Infrastructure`, as `IMailSender` and `Mail` are |

## Database

- **Two kinds of servers, one model.** PostgreSQL gets `vehicles.customer_id`, SQL Server gets `Vehicles.CustomerId`. The code writes neither of them: a table is named after its `DbSet`,
  a column after its property, and for PostgreSQL the package `EFCore.NamingConventions` writes them in small letters. All tables are in the default schema of the server.
- **Identifiers** are UUID version 7, made by the program, so one day a phone without a connection can make them too. They begin with the time. PostgreSQL sorts them by it and
  adds new rows at the end of an index. SQL Server sorts such values by their last bytes, which are random, so there they are in no order. Sort by a date, never by `Id`,
  except as the last key, so that pages do not overlap.
- **Time** is UTC (`DateTimeOffset`), shown in the time zone of the browser. A day without an hour is `DateOnly`.
- **Text** always has a maximum length. A short one, of up to 256 letters, ignores the letter case when it is compared, on both servers: names, phones, addresses, numbers of vehicles.
  A longer one, such as a description, is compared as PostgreSQL or SQL Server does it by itself, because in PostgreSQL such a search in long texts is very slow. `EntityConvention.cs` does this.
- **Amounts**, when they come, are `decimal` with a fixed precision and never a floating point number: `decimal(18,2)` for money, `decimal(18,4)` for unit prices,
  `decimal(12,3)` for quantities. A test refuses a column without a precision.
- **Nothing that can be deactivated is deleted.** Such an entity inherits `DeactivatableEntity`. It stays in the history and is no longer offered for choice, and a save that would delete it
  is refused. Queries say `WhereActive()` themselves, there is no hidden filter. The database also refuses to delete a row that another one refers to.
- **Two people at once.** Every entity has a `Version`, a number that grows with each save. The form of a user carries a hash of the security stamp, the e-mail and the roles
  instead, because the `ConcurrencyStamp` of Identity changes with every wrong password too. The form sends back the one it was opened with. When it is old, the save is refused
  and the change of the other person stays.
- **The same new thing at once.** Two people who save the same new name or e-mail in the same instant are stopped by the unique index, and one of them sees the error page.
  This is not handled further on purpose.
- **Traces.** Who created and changed an entity, and when, is filled in on save and never by hand. `ExecuteUpdate`, `ExecuteDelete` and SQL by hand go past this, so a test refuses them.
- **The tables of the accounts** follow ASP.NET Core Identity, only without `AspNet` in front of their names. What is said above of texts, of deleting and of `Version` holds for the entities in `Domain`, which inherit `Entity`.

## The start and the setup

`Program.cs` shows the whole start. With a command, such as `backup`, the program does only that and ends. Without one:

1. `DatabaseStartup` checks all settings. A mistake ends the program with one line that names the setting.
2. `DatabaseInitializer` waits up to a minute for the database, makes a backup if the tables have to change, and changes them. It adds the roles that are missing, because a new version may bring one. If the settings hold an administrator, it also sets up the garage.
3. When there is no database in the settings or no administrator in it, `SetupApp` opens: another small application that has nothing but the setup pages.
   When the setup is finished, it ends, and everything begins again from the first step on the same address.
4. Then the site is built and opens. This is the usual part of every ASP.NET Core application: the services, what every request passes through, and the routes.

So the pages of the setup do not exist while the site works. A database that does not answer, belongs to another program or was changed by a newer version never opens the setup,
because then a stranger could take over the garage. The program says why in the log and stops.

Only someone who can read the log of the server can go through the setup, because the code is there.

`/health/live` answers as long as the program runs, `/health/ready` only when the garage is set up and its database answers.

## Backup

- One image, three jobs. The services `app`, `backup` and `password` in `compose.yaml` are the same program with different commands.
- `BackupService` works with `pg_dump` and `pg_restore`, the tools of PostgreSQL, which are in the image. Their version has to be that of the server.
- A file gets its name only after it was restored in a second database, the `StagingDatabase`. In a restore that database takes the place of the real one.
  The lock for this is in PostgreSQL, so a backup and a restore never meet, wherever they were started.
- `backup every-day` is a program without a site, and `DailyBackupWorker` is its work in the background.
- The site does not see the backups. The service writes in `data/backup-status.json` how it goes, and `BackupMonitor` reads it for the pages.
- Before an upgrade `DatabaseInitializer` makes a backup in `data`. Without it nothing is changed. Only the command `migrate` and the environment `Development` do not ask for one.
- The keys of the cookies and `settings.json` are not in a backup: with the keys, whoever finds one could log in as anybody.
- A folder with backups belongs to one installation. `BackupFolder` keeps the identifier from `data/garage-id` there, in the file `belongs-to`, and refuses another one.
  A restore takes the folder over, so after a move the old computer no longer writes in it.
- The backup service runs as `root`, because the folder with the backups can be of anybody. The folder `data` belongs to the site, so the service follows no link there.

## Security

- Every page asks for a login unless it is marked as open. A test lists the open ones.
- A page asks for a policy from `Policies.cs`, such as `ManageGarage`, and never for a role. Which roles have it is in one place, `DependencyInjection.cs` of `Infrastructure`.
- The account is checked with every click, so a changed role or a deactivated account works at once.
- The browser runs scripts only from our own files. An entered text can never become a program.
- Passwords have at least twelve characters and are not easy to guess. There are no demands for capital letters or special signs.
- One place may send a form with a password ten times a minute. Fifty wrong passwords, from anywhere, lock the account for ten minutes: too few to guess one,
  and too many for a stranger to lock the owner out with a handful of tries.
- The answer to a failed login is always the same. It does not tell whether there is such an account.
- A login belongs to one garage. The cookie is signed with the keys in the folder `data` and named after the random `garage-id` there.
  A new garage starts with an empty `data`: a copy of another one would share its logins.
- Links in emails are made from the configured address and never from the request.

A security problem is reported as [Security](../.github/SECURITY.md) says.

## Several garages on one server

Each garage has its own database, so data can never mix, and one program serves one garage. Several garages are several programs with different settings.
The login, the mail settings, the setup and the update of the database count on that.
