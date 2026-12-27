
# Garage Buddy - Open Source Garage Management System

[![All Contributors](https://img.shields.io/github/contributors/dimitar-grigorov/GarageBuddy)](https://github.com/dimitar-grigorov/GarageBuddy/graphs/contributors)
![GitHub last commit](https://img.shields.io/github/last-commit/dimitar-grigorov/GarageBuddy.svg)
![GitHub code size in bytes](https://img.shields.io/github/languages/code-size/dimitar-grigorov/GarageBuddy)
[![License](https://img.shields.io/github/license/dimitar-grigorov/GarageBuddy.svg)](LICENSE)

**Garage Buddy** is an open source garage management system for car repair workshops: the customers, their cars and what is known about them, in one place and open from any browser, also on a phone.

The project is being revived. The foundation was rebuilt at the end of 2026 and the work on repairs, parts and history of each car comes next.

## What works now

- **Customers and vehicles**, with a catalogue of brands, models, fuel, gearbox and drive types.
- **Users with roles**: administrator, manager and mechanic.
- **First setup in the browser**: the program creates its database and asks for nothing that it can find out by itself.
- **Your own data**: it runs on your computer or server, with PostgreSQL or SQL Server.

## Install and run

With [Docker](https://www.docker.com/get-started):

```bash
git clone https://github.com/dimitar-grigorov/GarageBuddy
cd GarageBuddy
docker compose up -d
docker compose logs app
```

Open <http://localhost:8080> and enter the setup code from the last command.

The [installation guide](docs/INSTALLATION.md) explains how to run it without Docker, on the internet, with an existing database server, and how to make backups.

## Development

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0), and Docker for the tests.

```bash
dotnet run --project src/GarageBuddy.Web
dotnet test
```

The first command starts the site on <http://localhost:5000>, with the setup like in a new installation. How the code is divided and why is in [How GarageBuddy is built](docs/ARCHITECTURE.md).

## Technologies used
- ASP.NET Core 11 MVC with ASP.NET Core Identity
- Entity Framework Core 11
- PostgreSQL or SQL Server

## Third-Party
 - Based on [ASP.NET Core MVC template](https://github.com/NikolayIT/ASP.NET-Core-Template) by [Nikolay Kostov](https://github.com/NikolayIT)
 - Theme [Mazer Dashboard](https://github.com/zuramai/mazer) by [Zuramai](https://github.com/zuramai)
 - Custom [npm package](https://www.npmjs.com/package/@grigorov-it/mazer) build on top of the Mazer theme.
 
## Contributing

Garage Buddy is an open source project, and we welcome contributions from the community. If you find any bugs, have feature suggestions, or want to help improve the system, please feel free to submit issues and pull requests.

## License

Garage Buddy is released under the [MIT License](https://github.com/dimitar-grigorov/GarageBuddy/blob/main/LICENSE).
