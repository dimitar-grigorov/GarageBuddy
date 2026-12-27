# Contributing

- Found a mistake? Open an issue and say how to repeat it.
- A small fix can come directly as a pull request.
- For anything bigger, open an issue first, so that nobody works in vain.

## See your changes at once

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and Docker. Start a database once, it comes back by itself with Docker:

```bash
docker run -d --name garagebuddy-dev --restart unless-stopped -p 127.0.0.1:15433:5432 -e POSTGRES_PASSWORD=Only-for-development-1 postgres:18
```

If Docker is on another machine, write `ssh me@192.168.1.10` in front of that line, and keep this open in a second window while you work:

```bash
ssh -N -L 15433:127.0.0.1:15433 me@192.168.1.10
```

Then start the program from the root of the repository:

```bash
dotnet watch --project src/GarageBuddy.Web
```

It opens <http://localhost:5000> with a few made-up customers. Log in as `admin@example.com` with the password `Only-for-development-1`.
Now change a file, save it and look at the browser:

- Pages, styles, scripts and most of the C# code are there in about a second, and so is a mistake that does not compile.
- When the running program cannot take a change, it starts again by itself in five to ten seconds. You stay logged in.
- Press Ctrl+R in the window of `dotnet watch` after a new `.cshtml` file, a new migration, a change in `appsettings.json` or in code that runs only at the start.
- Stop it with Ctrl+C before `dotnet test`. On Windows a running program does not let its files be built again.

Mails are written as files in `src/GarageBuddy.Web/data/mails`. `docker rm --force --volumes garagebuddy-dev` removes the database.

To work on the setup pages, or with a database server of your own, add `--launch-profile Setup`. What you enter there stays in `src/GarageBuddy.Web/data`;
delete that folder to be asked again.

## Before a pull request

1. Read [How GarageBuddy is built](../docs/ARCHITECTURE.md).
2. Run `dotnet test`. It needs Docker.
3. Run `dotnet format GarageBuddy.slnx --severity warn`.
4. If the model has changed, add a migration for both databases.
5. If the program can do something new, add a line to the [list of features](../docs/FEATURES.md).

One pull request is for one thing. Your code is published under the MIT License.
