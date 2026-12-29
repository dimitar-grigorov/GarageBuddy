# GarageBuddy

[![Test](https://github.com/dimitar-grigorov/GarageBuddy/actions/workflows/test.yml/badge.svg)](https://github.com/dimitar-grigorov/GarageBuddy/actions/workflows/test.yml)

GarageBuddy is a free, open source program for car repair workshops. It keeps your customers and their cars in one place, and you open it in a browser, on a computer or on a phone.
It runs on your own computer or server, with a database of your own.

![The list of vehicles in GarageBuddy, with registration number, brand, model, customer and date of manufacture](docs/images/vehicles.png)

It is at an early stage: it does not keep repairs and parts yet, and there is no release. These things work:

- **Customers and their cars**: contacts, registration number, VIN, engine, gearbox and notes.
- **A catalogue** of common car brands and models, which you can change.
- **Accounts** for administrators, managers and mechanics, with different rights.
- **Setup in the browser**, protected by a code from the log of the program.
- **A backup every day**, when it runs with Docker.

The [list of features](docs/FEATURES.md) has everything.

## Try it

You need [Docker](https://www.docker.com/get-started) 25 or newer with Compose 2.24 or newer, and [git](https://git-scm.com/downloads).

```bash
git clone https://github.com/dimitar-grigorov/GarageBuddy
cd GarageBuddy
docker compose up -d --build --wait
docker compose logs app
```

The first start takes a few minutes, because it builds the program. The last command shows the setup code.

Open <http://localhost:8080>, enter the code, then a name for the garage and your own e-mail and password. If you only want to look around, let the setup add a few made-up customers.
To remove it all, run `docker compose down --volumes` and then delete the folder.

## Documents

| | |
| --- | --- |
| [Installing GarageBuddy](docs/INSTALLATION.md) | With Docker or without it, on the internet, a new version, and what to do when something does not work |
| [Configuration](docs/CONFIGURATION.md) | All settings, mail, another database server |
| [Backup](docs/BACKUP.md) | How the data is kept safe, brought back and moved to another machine |
| [What GarageBuddy can do](docs/FEATURES.md) | The full list of features |
| [How GarageBuddy is built](docs/ARCHITECTURE.md) | For developers: how the code is divided and why, and where a new thing goes |
| [Contributing](.github/CONTRIBUTING.md) | For developers: how to start it so that a change is seen at once, tests and releases |

GarageBuddy is written in C# with ASP.NET Core 11 and Entity Framework Core 11. Bugs and ideas are welcome in the [issues](https://github.com/dimitar-grigorov/GarageBuddy/issues),
and so are pull requests. A security problem is reported [in private](.github/SECURITY.md).

## Credits

- The first version grew from the [ASP.NET Core template](https://github.com/NikolayIT/ASP.NET-Core-Template) by [Nikolay Kostov](https://github.com/NikolayIT).
- The pages use the [Mazer](https://github.com/zuramai/mazer) theme by [Zuramai](https://github.com/zuramai), in [our own build](https://www.npmjs.com/package/@grigorov-it/mazer).
- The list of common passwords is a part of [SecLists](https://github.com/danielmiessler/SecLists) by Daniel Miessler (MIT).

## License

[MIT](LICENSE)
