# GarageBuddy

[![Test](https://github.com/dimitar-grigorov/GarageBuddy/actions/workflows/test.yml/badge.svg)](https://github.com/dimitar-grigorov/GarageBuddy/actions/workflows/test.yml)

GarageBuddy is a free, open source program for car repair workshops. It keeps your customers and their cars in one place, and you open it in a browser, on a computer or on a phone. It runs on your own computer or server, with a database of your own.

It is at an early stage. The foundation was rebuilt at the end of 2026, and the program does not keep repairs and parts yet.

## What works now

- **Customers and their cars**: contacts, registration number, VIN, engine, gearbox and notes.
- **A catalogue** of common car brands and models, which you can change.
- **Accounts** for administrators, managers and mechanics, with different rights.
- **Setup in the browser**, protected by a code from the log of the program.
- **A backup every day**, when it runs with Docker.

The [list of features](docs/FEATURES.md) has everything.

## Try it

You need [Docker](https://www.docker.com/get-started) 25 or newer with Compose 2.24 or newer.

```bash
git clone https://github.com/dimitar-grigorov/GarageBuddy
cd GarageBuddy
docker compose up -d --build --wait
docker compose logs app
```

The first start takes a few minutes, because it builds the program. The last command shows the setup code.

Open <http://localhost:8080>, enter the code, then a name for the garage and your own e-mail and password. If you only want to look around, let the setup add a few made-up customers.

The [installation guide](docs/INSTALLATION.md) explains how to run it without Docker, how to open it to the internet, and how to send mail, restore a backup and install a new version.

## Development

GarageBuddy is written in C# with ASP.NET Core 11 and Entity Framework Core 11. You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and Docker, on your computer or on another one. [Contributing](.github/CONTRIBUTING.md) shows how to start the program so that every change is seen in the browser at once.

[How GarageBuddy is built](docs/ARCHITECTURE.md) describes how the code is divided and why. Bugs and ideas are welcome in the [issues](https://github.com/dimitar-grigorov/GarageBuddy/issues), and so are pull requests.

## Credits

- The first version grew from the [ASP.NET Core template](https://github.com/NikolayIT/ASP.NET-Core-Template) by [Nikolay Kostov](https://github.com/NikolayIT).
- The pages use the [Mazer](https://github.com/zuramai/mazer) theme by [Zuramai](https://github.com/zuramai), in [our own build](https://www.npmjs.com/package/@grigorov-it/mazer).
- The list of common passwords is a part of [SecLists](https://github.com/danielmiessler/SecLists) by Daniel Miessler (MIT).

## License

[MIT](LICENSE)
