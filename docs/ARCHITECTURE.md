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

| Project | What is in it |
| --- | --- |
| `Kernel` | The few things everybody needs: the base of a record, `Result`, a page of a list, sending mail, who the current user is |
| `Access` | Users, roles, login, passwords. The only place that knows ASP.NET Core Identity |
| `Settings` | The garage itself |
| `Vehicles` | Customers, vehicles, brands, models |
| `Infrastructure` | The database context, the rules for all tables, the mail server, the first installation |
| `Migrations.*` | The history of the database, separately for each kind of server |
| `Web` | Pages, the setup, the start of the program |

`tests/GarageBuddy.Tests/ArchitectureTests.cs` fails when one of these agreements is broken.

## How a change travels

1. A controller receives a form as an input class, for example `VehicleInput`. The rules for single fields are attributes on it.
2. It calls a service of the module, `VehicleService.UpdateAsync`. The service repeats the rules of the input, because not every caller is a form,
   and checks what needs the database.
3. The service changes the record and saves. A record can be read everywhere but changed only inside its module: its setters are `internal`.
4. An expected failure comes back as a `Result` with a stable code and the field it is about. Exceptions are only for what nobody expects.

Services work directly with `DbContext`. It already is a repository and a unit of work, and another layer over it would only hide what the query does.

## A new business area

1. A project `src/GarageBuddy.<Area>` that knows `Kernel` and the areas it is built upon.
2. A `<Area>Module.cs` with the name of the schema and one method that registers the services. Copy it from `VehiclesModule.cs`.
3. One line in `InfrastructureModule.cs` and one in `GarageDbContext.cs`.
4. A migration for both databases, see below.
5. The agreements in `ArchitectureTests.cs`.

A new area is worth it when it can be explained in one sentence without the word "and". Otherwise it is a folder in an existing one.

## Database

- **Two kinds of servers, one model.** PostgreSQL gets `vehicles.vehicles.customer_id`, SQL Server gets `Vehicles.Vehicles.CustomerId`.
  The code writes neither of them: `ModelConventions.cs` does it for every table.
- **Each area has its schema.** Relations between areas are ordinary foreign keys.
- **Identifiers** are UUID version 7, made by the program. They are ordered by time, so indexes stay compact, and a phone without a connection can make them too.
- **Time** is UTC (`DateTimeOffset`), shown in the time zone of the browser. A day without an hour is `DateOnly`.
- **Text** ignores the letter case when it is compared, on both servers, and always has a maximum length.
- **Money**, when it comes: `decimal(18,2)` for amounts, `decimal(18,4)` for unit prices, `decimal(12,3)` for quantities. Never a floating point number.
- **Nothing is deleted.** A record that is not needed is deactivated: it stays in the history and is no longer offered for choice.
  Queries say `.Active()` themselves, there is no hidden filter.
- **Two people at once.** Every record has a `Version`. A save with an old one is refused instead of overwriting the change of the other.
- **Traces.** Who and when are filled in on save by `AuditInterceptor`.

After a change in the model:

```bash
dotnet tool restore
dotnet ef migrations add <Name> -p src/GarageBuddy.Migrations.PostgreSql -o Migrations
dotnet ef migrations add <Name> -p src/GarageBuddy.Migrations.SqlServer -o Migrations
```

A test fails if one of them is forgotten. A migration must not break the previous version of the program: first add the new column, remove the old one in a later version.

## Start and first setup

`Launcher` starts the garage only when there is a database, it is up to date and there is an administrator. Otherwise it starts another small application that has
nothing but the setup pages. When the setup is finished, that application ends and the real one takes its place on the same address, so the setup cannot be reached
afterwards at all.

A database that does not answer, belongs to another program or was changed by a newer version never opens the setup. The program says why in the log and stops.

Only someone who can read the log of the server can go through the setup, because the code is there.

## Security

- Every page asks for a login unless it is marked as open. A test lists the open ones.
- The browser runs scripts only from our own files. An entered text can never become a program.
- Passwords: at least twelve characters, not a known or repeated word, no demands for special signs.
- Five wrong tries stop only the place they come from, for ten minutes, so nobody can lock the owner out. Fifty from anywhere lock the account.
- The answer to a failed login is always the same. It does not tell whether there is such an account.
- A login belongs to one garage. The cookie is signed with the keys in the folder `data`, and the address of the database is a part of its name and signature.
  A new garage starts with an empty `data`, not with a copy of another one.
- Links in mails are made from the configured address and never from the request.

## Several garages on one server

Each garage has its own database, so data can never mix, and one program serves one garage. Several garages are several programs with different settings.
Which database a request works with is decided in a single place, in `InfrastructureModule.cs`.

## Tests

The tests run against real PostgreSQL and SQL Server, because a substitute in memory hides exactly the mistakes worth finding.
Mails go to [Mailpit](https://mailpit.axllent.org), a real mail server that keeps every mail and delivers none.

```bash
dotnet test
```

They need only Docker and start the servers by themselves. To use servers that already run, set `GARAGEBUDDY_TEST_POSTGRESQL` and
`GARAGEBUDDY_TEST_SQLSERVER` to connection strings of a user who may create databases, and `GARAGEBUDDY_TEST_MAIL` to the host and the two
ports of Mailpit, for example `127.0.0.1:1025:8025`. Every group of tests makes its own database and removes it.
