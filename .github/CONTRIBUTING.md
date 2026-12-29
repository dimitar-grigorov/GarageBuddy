# Contributing

- Found a mistake? Open an issue and say how to reproduce it.
- A small fix can come directly as a pull request.
- For anything bigger, open an issue first, so that nobody works in vain.

How the code is divided and where a new thing goes is in [How GarageBuddy is built](../docs/ARCHITECTURE.md). This page is about working on it:
[starting it](#see-your-changes-at-once), [the files in the root folder](#files-in-the-root-folder), [migrations](#migrations), [tests](#tests),
[what GitHub checks](#what-github-checks), [new versions of what we use](#new-versions-of-what-we-use), [releases](#releases).

## See your changes at once

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and Docker. Start a database once, it comes back by itself with Docker:

```bash
docker run -d --name garagebuddy-dev --restart unless-stopped -p 127.0.0.1:15433:5432 -e POSTGRES_PASSWORD=Only-for-development-1 postgres:18-trixie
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

Emails are not sent, because there is no mail server in these settings. How to see them is [below](#the-whole-installation).
`docker rm --force --volumes garagebuddy-dev` removes the database.

To work on the setup pages, or with a database server of your own, add `--launch-profile Setup`. What you enter there stays in `src/GarageBuddy.Web/data`;
delete that folder to be asked again.

## Files in the root folder

| File | What it is for |
| --- | --- |
| `GarageBuddy.slnx` | The list of all projects. Open this one in Visual Studio or Rider |
| `Directory.Build.props` | What all projects have in common: the version of .NET and how strict the compiler is. .NET finds it by its name |
| `Directory.Packages.props` | The versions of all libraries in one place. A project names a library without a version |
| `global.json` | Which .NET SDK builds the code |
| `.config/dotnet-tools.json` | The tools for this repository, such as the one for migrations. `dotnet tool restore` installs them, only for this folder |
| `.editorconfig` | The style of the code. The editor and the compiler read it |
| `.gitattributes`, `.gitignore` | Rules for git: the same line endings everywhere, and what is not kept |
| `compose.yaml` | How Docker runs the program. It is also the file that a release gives to its users |

The image for Docker is described in `src/GarageBuddy.Web/Dockerfile`.

## Building

```bash
dotnet build
```

The style is that of .NET itself. `.editorconfig` has only what differs or needs a choice, with the reason beside it, and `dotnet format` puts most of it right by itself.
On your computer a mistake in the style is a warning. On GitHub it stops the build.

## Migrations

A migration is a step that changes the tables. It is generated from the difference between the entities and the last migration, once for each kind of database server:

```bash
dotnet tool restore
dotnet ef migrations add ColourOfVehicle -p src/GarageBuddy.Migrations.PostgreSql
dotnet ef migrations add ColourOfVehicle -p src/GarageBuddy.Migrations.SqlServer
```

Read what was generated before you keep it. No server is needed for this, and the program applies the migration when it starts. A test fails if one of the two is forgotten.

To take back the last one, which nobody has applied yet:

```bash
dotnet ef migrations remove --offline -p src/GarageBuddy.Migrations.PostgreSql
dotnet ef migrations remove --offline -p src/GarageBuddy.Migrations.SqlServer
```

Until the first release the migrations may be deleted and made again as a single one. After it never, because an installation with data knows them by name.

## Tests

```bash
dotnet test
```

There are two projects:

- `tests/GarageBuddy.UnitTests` needs no server, so it also runs alone: `dotnet test tests/GarageBuddy.UnitTests`.
- `tests/GarageBuddy.IntegrationTests` works with real PostgreSQL and SQL Server, because a substitute in memory hides exactly the mistakes worth finding, and with
  [Mailpit](https://mailpit.axllent.org), a mail server that keeps every mail and delivers none. It needs only Docker and starts the servers by itself.
  Every class has a database of its own and removes it.

The folders are those of the tested code, without the ones that only sort it by kind, such as `Services` or `Models`.
A class is named after what it tests: `BrandService` from `Application/Vehicles/Services` is tested in `Application/Vehicles/BrandServiceTests`.
A test is named `Method_Scenario_ExpectedBehavior`. For pages the first word is the page or what a person does there.
Some test data is in Bulgarian on purpose, because searching and saving have to work with more than Latin letters.

| A test about | goes to | and inherits |
| --- | --- | --- |
| a plain class, an input or an entity | `UnitTests`, in the folder of that code | |
| the rules and the queries of a service | `IntegrationTests/Application/<Area>` | `ServiceTestBase`, which runs it on both databases |
| a page and its form | nowhere, `PageTests` finds every page by itself. A new kind of record is added to `Support/Samples.cs` | |
| what a person does on several pages | `IntegrationTests/Web` | `PageTestBase`, which opens a garage and logs people in |
| the start, the setup or a command | `IntegrationTests`, in the folder of that code | `EmptyServerTestBase`, which starts the site or the setup and gives every test a server without a database |
| who may open a page | the lists in `IntegrationTests/Web/AuthorizationTests.cs` | |
| how the code is divided | `UnitTests/ArchitectureTests.cs` | |

### Without Docker on your computer

When Docker is on another machine that you reach over SSH, this starts the servers there, runs the tests here and removes the servers at the end:

```powershell
tests/run.ps1 me@192.168.1.10
tests/run.ps1 me@192.168.1.10 -Filter LoginTests
```

To use servers that already run, set `GARAGEBUDDY_TEST_POSTGRESQL` and `GARAGEBUDDY_TEST_SQLSERVER` to connection strings of a user who may create
databases, and `GARAGEBUDDY_TEST_MAIL` to the host and the two ports of a Mailpit that accepts any login, for example `127.0.0.1:1025:8025`.
`tests/compose.servers.yaml` shows how to start all three.

### The whole installation

Two scripts in `tests/docker` try the real image. They need Docker and Bash, and run beside a real installation without touching it:

- `test-installation.sh` does what a person does: builds and starts the program, sets up a garage through the pages, changes a forgotten password with the link from the mail and
  brings the garage back from its backup.
- `test-backup.sh` tries what can go wrong with a backup: a full disk, a damaged file, a database that is down, an empty machine.

To see the emails of a garage in Docker, start it with a mail box that delivers nothing. They are on <http://localhost:8025>, only on this machine:

```bash
docker compose -f compose.yaml -f tests/docker/compose.testmail.yaml up -d
```

The way back is `docker compose up -d --remove-orphans`.

## Before a pull request

1. Run `dotnet test`.
2. Run `dotnet format GarageBuddy.slnx --severity warn`.
3. If the tables have changed, add a [migration](#migrations) for both kinds of servers.
4. If the program can do something new, add a line to the [list of features](../docs/FEATURES.md).

One pull request is for one thing. Your code is published under the MIT License.

## What GitHub checks

Two of the files in `.github/workflows` run for every change, except in documents, and every Monday, because a new version of a server or a newly found vulnerability breaks
things without a change here:

- `test.yml`: the build, the format, all tests, and both scripts from `tests/docker` on ordinary and ARM processors. The page of each run shows how much of the code the tests reach.
- `codeql.yml`: a search for security mistakes in the code.

## New versions of what we use

Dependabot opens pull requests with them once a month, as `.github/dependabot.yml` says, and at once when a new version fixes a vulnerability.
These it does not see, or sees only in part, so they are changed by hand:

- **The next major version of .NET.** `TargetFramework` and `AnalysisLevel` in `Directory.Build.props`, `global.json` and the `Dockerfile` change together,
  and then the guides that name the version.
- **The next major version of PostgreSQL.** The tools for the backups have to be of the same version as the server, so `compose.yaml` and the `Dockerfile` change together.
  An installation has to move its data by hand, otherwise its database does not start.
- **The next Debian under PostgreSQL**, the word `trixie` in the name of the image. A newer Debian changes the rules for comparing texts, and the indexes are sorted by the old ones.
  So an installation makes a backup before the change and restores it in an empty database after it.
- **The next Ubuntu.** `ubuntu:26.04` and the word `resolute` in the `Dockerfile` are the same release and change together.
- **The scripts and styles from others.** They are listed in `src/GarageBuddy.Web/libman.json` and copied in `wwwroot/lib` and `wwwroot/themes`, so that a page asks nobody else for them.
  After a change of a version there, `libman restore` from the [tool of Microsoft](https://learn.microsoft.com/aspnet/core/client-side/libman/libman-cli) downloads them again.
- **The servers that the tests start by themselves**, in `tests/GarageBuddy.IntegrationTests/TestServers.cs`. They are the same as in `tests/compose.servers.yaml`.

## Releases

A release is a tag:

```bash
git tag v0.1.0
git push origin v0.1.0
```

Then `release.yml` runs all checks, publishes the image for ordinary and ARM processors with a signed record of how it was built, and prepares the release on GitHub with `compose.yaml` in it.
There it waits for a few words about what is new and for the button "Publish". Only after the button the image becomes `latest`, which an installation takes by itself.
Started by hand on a branch, `release.yml` runs the checks, builds the image and publishes nothing.

The first release needs three things more:

1. Put the migrations together, for the last time.
2. Take out the sentences which say that there is no release: in the [README](../README.md), in [Installing GarageBuddy](../docs/INSTALLATION.md#from-a-release-without-git) and
   [Going back](../docs/INSTALLATION.md#going-back), and [here](#migrations).
3. After "Publish" check that everybody can download the image. A new package on GitHub may be private at first.
