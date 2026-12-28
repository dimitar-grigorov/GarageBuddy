# How GarageBuddy is built

One program, one database, one garage. The code is divided by what the garage does, not by technical layers: to change something
about vehicles you open `GarageBuddy.Vehicles` and find there the tables, the rules and the queries for vehicles.

## Projects

An arrow means "knows about". It never points the other way.

```mermaid
flowchart BT
    Kernel
    Access --> Kernel
    Settings --> Kernel
    Vehicles --> Access
    Infrastructure --> Access & Settings & Vehicles
    PostgreSql[Migrations.PostgreSql] --> Infrastructure
    SqlServer[Migrations.SqlServer] --> Infrastructure
    Web --> PostgreSql & SqlServer
```

| Project | Type | What is in it |
| --- | --- | --- |
| `Kernel` | class library | The few things everybody needs: the base of a record, `Result`, a page of a list, sending mail, who the current user is |
| `Access` | class library | Users, roles, login, passwords. The only module that works with ASP.NET Core Identity |
| `Settings` | class library | The garage itself |
| `Vehicles` | class library | Customers, vehicles, brands, models |
| `Infrastructure` | class library | The database context, the rules for all tables, sending mail, the first installation, the backups |
| `Migrations.*` | class library | The history of the database, separately for each kind of server |
| `Web` | ASP.NET Core MVC application | Pages, the setup, the start of the program |
| `GarageBuddy.Tests` | NUnit test project | The tests of everything above |

Only `Web` can be started, all the rest becomes `.dll` files next to it. It answers with finished pages (HTML). There is no API yet; when a
mobile application needs one, it is a few more controllers in `Web` over the same services.

Every type is in a file with its name, and a namespace follows the folder. The style is the one that Microsoft recommends. What we chose where it leaves a choice is
in `.editorconfig`, and the build checks it.

`tests/GarageBuddy.Tests/ArchitectureTests.cs` fails when one of these agreements is broken.

## Files in the root folder

They are here because the tools look for them in this place or in the folders above a project.

| File | Who reads it | What it is for |
| --- | --- | --- |
| `GarageBuddy.slnx` | Visual Studio, `dotnet` | The list of projects, like a project group. The new, shorter format of `.sln` |
| `Directory.Build.props` | every project | Settings common to all projects, such as the version of .NET, written once instead of nine times |
| `Directory.Packages.props` | every project | The versions of all libraries. A project says only which one it needs |
| `global.json` | `dotnet` | Which SDK builds the program |
| `.editorconfig` | the editor, the compiler | How the code is formatted |
| `.gitattributes`, `.gitignore` | git | Line ends that work on Linux too, and what is not kept |
| `compose.yaml` | Docker | The whole installation |

## How a change travels

1. A controller receives a form as an input class, for example `VehicleInput`. The rules for single fields are attributes on it.
2. It calls a service of the module, `VehicleService.UpdateAsync`. The service repeats the rules of the input, because not every caller is a form,
   and checks what needs the database.
3. The service changes the record and saves. A record can be read everywhere but changed only inside its module: its setters are `internal`.
4. An expected failure comes back as a `Result` with a stable code and the field it is about. Exceptions are only for what nobody expects.

Services work directly with `DbContext`. It already is a repository and a unit of work, and another layer over it would only hide what the query does.

## A new business area

1. A project `src/GarageBuddy.<Area>` that knows `Kernel` and the areas it is built upon. Add it to `GarageBuddy.slnx`, to the references in
   `GarageBuddy.Infrastructure.csproj`, and its namespace to `GarageBuddy.Web.csproj`, `_ViewImports.cshtml` and `GarageBuddy.Tests.csproj`.
2. A `<Area>Module.cs` with the name of the schema and one method that registers the services. Copy it from `VehiclesModule.cs`.
3. One line, and its `using`, in `InfrastructureModule.cs` and in `GarageDbContext.cs`.
4. A migration for both databases, see below.
5. What the area may know, in `ArchitectureTests.cs`.
6. Pages: a controller, a list and a form. `RecordController` and `_Form.cshtml` are for simple records with one form. A page with more on it, such as
   photos or lines, gets a controller of its own.

A new area is worth it when it can be explained in one sentence without the word "and". Otherwise it is a folder in an existing one.

## Database

- **Two kinds of servers, one model.** PostgreSQL gets `vehicles.vehicles.customer_id`, SQL Server gets `Vehicles.Vehicles.CustomerId`.
  The code writes neither of them: `ModelConventions.cs` does it for every table.
- **Each area has its schema.** Relations between areas are ordinary foreign keys.
- **Identifiers** are UUID version 7, made by the program. They are ordered by time, so indexes stay compact, and one day a phone without a connection can make them too.
- **Time** is UTC (`DateTimeOffset`), shown in the time zone of the browser. A day without an hour is `DateOnly`.
- **Text** ignores the letter case when it is compared, on both servers, and always has a maximum length.
- **Money**, when it comes: `decimal(18,2)` for amounts, `decimal(18,4)` for unit prices, `decimal(12,3)` for quantities. Never a floating point number.
- **What can be deactivated is not deleted.** It stays in the history and is no longer offered for choice. A save that would delete it is refused.
  Queries say `.Active()` themselves, there is no hidden filter. Lines inside a record are really removed, with `db.Remove`.
- **Two people at once.** Every record has a `Version`. A save with an old one is refused instead of overwriting the change of the other.
- **Traces.** Who and when are filled in on save by `AuditInterceptor`.

After a change in the model:

```bash
dotnet tool restore
dotnet ef migrations add <Name> -p src/GarageBuddy.Migrations.PostgreSql -o Migrations
dotnet ef migrations add <Name> -p src/GarageBuddy.Migrations.SqlServer -o Migrations
```

A test fails if one of them is forgotten. The last one is taken back with `dotnet ef migrations remove --offline -p <project>`.

Every migration brings a thousand generated lines, so from time to time they are put together. Do it right before a release, when the last release already
has them all: delete the folder `Migrations` in both projects and add one named after that release. Two things have to come
with it. The program replaces the old names in the table `__EFMigrationsHistory` with the new one, otherwise `DatabaseCheck` takes such a database for a
newer one and refuses it. And the release says that a database older than the previous version goes through that version first.

## Start and first setup

`Launcher` starts the garage only when there is a database, it is up to date and there is an administrator. Otherwise it starts another small application that has
nothing but the setup pages. When the setup is finished, that application ends and the real one takes its place on the same address, so the setup cannot be reached
afterwards at all.

A database that does not answer, belongs to another program or was changed by a newer version never opens the setup. The program says why in the log and stops.

Only someone who can read the log of the server can go through the setup, because the code is there.

A new setting is a property of a `*Settings` class, and its check is `Validate` in the place that registers the class. Every command looks at all its settings first,
and a mistake ends the program with one line that names the setting.

`/health/live` answers as long as the program runs, `/health/ready` only when the garage is set up and its database answers.

## Backup

- One image, three jobs. The services `app`, `backup` and `password` in `compose.yaml` are the same program with different commands, see `Program.cs`.
- `GarageBackup` runs `pg_dump` and `pg_restore`, which are in the image. Their version has to be that of the server, so a new version of PostgreSQL is changed
  in `compose.yaml` and in the `Dockerfile` together.
- A file gets its name only after it was restored in a second database. `TrialDatabase` does this and also the change of places during a restore.
  Its lock is in PostgreSQL, so a backup and a restore never meet, wherever they were started.
- `backup every-day` is a small program without a site, and `DailyBackup` is its background service. Work in the background is always a `BackgroundService`, as the mails for a new password are.
- The site does not see the backups. `DailyBackup` writes in `data/backup-status.json` how it goes, and `BackupMonitor` reads it for the pages.
- Before an upgrade of the database `StartupPreparation` makes a backup in `data`. Without it nothing is changed. The command `migrate` and the environment `Development` do not ask for one.
- The cookie keys and `settings.json` are not in a backup: with the keys, whoever finds one could log in as anybody.
- A folder with backups belongs to one installation. `BackupFolder` keeps the identifier from `data/garage-id` there, in the file `belongs-to`, and refuses another one.
  A restore takes the folder over, so after a move the old computer no longer writes in it.
- Before a restore the garage is kept in a file. When that is impossible, its database stays under the name `<database>_before_restore`, which the program never removes.
- The backup service runs as `root`, because the folder with the backups can be of anybody. The folder `data` belongs to the site, so the service follows no link there.

## Security

- Every page asks for a login unless it is marked as open. A test lists the open ones.
- The browser runs scripts only from our own files. An entered text can never become a program.
- Passwords: at least twelve characters, not a known or repeated word, no demands for special signs.
- Five wrong tries stop only the place they come from, for ten minutes, so a stranger does not lock the owner out with a few guesses. Fifty tries from
  anywhere lock the account itself, also for ten minutes.
- The answer to a failed login is always the same. It does not tell whether there is such an account.
- A login belongs to one garage. The cookie is signed with the keys in the folder `data` and named after the random `garage-id` there.
  A new garage starts with an empty `data`: a copy of another one would share its logins.
- Links in mails are made from the configured address and never from the request.

## Several garages on one server

Each garage has its own database, so data can never mix, and one program serves one garage. Several garages are several programs with different settings.
The login, the mail settings, the setup and the update of the database count on that.

## Tests

The tests run against real PostgreSQL and SQL Server, because a substitute in memory hides exactly the mistakes worth finding.
Mails go to [Mailpit](https://mailpit.axllent.org), a real mail server that keeps every mail and delivers none.

```bash
dotnet test
```

They need only Docker and start the servers by themselves. Every group of tests makes its own database and removes it.

| A test about | goes to | and runs on |
| --- | --- | --- |
| the rules and the queries of an area | `Modules/<Area>Tests.cs`, copied from `VehicleTests.cs` | both databases |
| a page and its form | nowhere: `PageTests` finds every page by itself. Only a new kind of record is added to `Samples.cs` | both databases |
| what a person does on several pages | a class in `Web/` after `SiteTestBase`, which opens a garage and logs people in | both databases |
| who may open a page | the list of each role in `SecurityTests.cs` | PostgreSQL, because the rights do not depend on it |

Without Docker on your computer, but with it on another machine that you reach over SSH, this starts the servers there, runs the tests here and
removes the servers at the end:

```powershell
tests/run.ps1 me@192.168.1.10
tests/run.ps1 me@192.168.1.10 -Filter MailTests
```

To use servers that already run, set `GARAGEBUDDY_TEST_POSTGRESQL` and `GARAGEBUDDY_TEST_SQLSERVER` to connection strings of a user who may create
databases, and `GARAGEBUDDY_TEST_MAIL` to the host and the two ports of a Mailpit that accepts any login, for example `127.0.0.1:1025:8025`.
`tests/compose.servers.yaml` shows how to start all three.

One more check goes through the whole installation the way a person does: `tests/smoke.sh` builds the image, sets up a garage through
the pages, changes a forgotten password with the link from the mail and brings a garage back from its backup. `tests/backup.sh` tries what can go wrong with a
backup: a full disk, a damaged file, a database that is down, an empty machine. Both need Docker and Bash, and run beside a real installation without touching it.

## Checks and releases

GitHub runs the same for every change and once a week, because a new version of a server or a newly found weakness breaks things without a change here:

- `test.yml`: the code with its format and tests, and the installation from the image on both kinds of processors. The page of each run shows how much of the code the tests reach.
- `codeql.yml`: a search for security mistakes in the code.
- `dependabot.yml`: once a month, pull requests with the new versions of what we use.

A release is a tag. `release.yml` runs the tests, publishes the image for ordinary and ARM processors with a signed record of how it was built, and
prepares the release on GitHub. It waits there for a few words about what is new and for the button "Publish".
Only after the button the image becomes `latest`, which an installation takes by itself:

```bash
git tag v0.1.0
git push origin v0.1.0
```
