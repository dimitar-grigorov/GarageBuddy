# Installing GarageBuddy

There are two ways: with Docker, where one command starts everything, or as a program next to your own database server.
In both cases the rest is asked in the browser.

## With Docker

You need [Docker](https://www.docker.com/get-started) 25 or newer with Compose 2.24 or newer.

```bash
git clone https://github.com/dimitar-grigorov/GarageBuddy
cd GarageBuddy
docker compose up -d --build --wait
docker compose logs app
```

The last command shows the **setup code**. Open <http://localhost:8080>, enter the code, then the name of the garage and
your own e-mail and password. That is all: the database is created by itself and nobody has to invent a password for it.

- From another computer or a phone write the address of this one, such as `http://192.168.1.20:8080`.
- Without `--build` Docker takes the published program, which may be of another version than this folder.

To use another port, write `GARAGEBUDDY_PORT=80` in a file `.env` next to `compose.yaml`. The settings below go to the same file, one on a line.
Put a value with `$` in it in single quotes. After a change run `docker compose up -d --wait`. It ends with an error when the site cannot start
with the new settings, and `docker compose logs app` says why.

A second garage on the same computer needs a folder of its own with everything from the repository, and in the `.env` there another name and another port:

```
COMPOSE_PROJECT_NAME=second
GARAGEBUDDY_PORT=8081
```

Write them before the first start. Without the name the second folder takes over the first garage.

## Without Docker

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) to build it, the ASP.NET Core 11 runtime to run it,
and one of these database servers:

- PostgreSQL 18 or newer, recommended;
- SQL Server 2022 or newer, the free Express edition is enough.

```bash
dotnet publish src/GarageBuddy.Web -c Release -o publish
cd publish
dotnet GarageBuddy.Web.dll --urls http://localhost:8080
```

The setup code is in the window of the program. The setup asks for the address of the database server, a user and a password.
If the database does not exist, it is created, provided that the user is allowed to do so.

The settings and the keys that sign the login cookies go to the folder `data`. Keep it when you install a new version.
The password of the database is inside, so on Windows only the account that started the program first, the system and the administrators can open it.
If another account starts it later, give that account rights on `data`.

A PostgreSQL server on another machine should be used only over an encrypted and verified connection. The setup in the browser does not ask for that,
so give it a whole connection string with `SSL Mode=VerifyFull` in the setting `Database__ConnectionString`.

## Settings

Everything can also be given from outside: as an environment variable (`Site__PublicUrl`), which with Docker means a line in `.env`,
as a file in `/run/secrets` with the same name, or in `data/settings.json`. The environment wins over the files.

| Setting | Meaning |
| --- | --- |
| `Database__Provider` | `PostgreSql` or `SqlServer` |
| `Database__Host`, `Database__Port`, `Database__Name`, `Database__User`, `Database__Password` | Where the database is. With Docker see [below](#another-database-server-with-docker) |
| `Database__TrustServerCertificate` | `true` accepts a self-signed certificate of SQL Server. Only for a server of your own |
| `Database__ConnectionString` | A whole connection string instead of the separate fields |
| `Database__MigrateOnStart` | `false` if you want to update the database yourself, see below |
| `Site__PublicUrl` | The address people type, with `http://` or `https://` in front. Links in mails are made from it |
| `Site__TrustedProxies__0` | The address or the network of a reverse proxy in front of the program. For a second one `Site__TrustedProxies__1` |
| `Mail__Host`, `Mail__Port`, `Mail__User`, `Mail__Password`, `Mail__From`, `Mail__FromName` | Mail server for the link after a forgotten password. The connection has to be encrypted, with a certificate that can be checked |
| `Mail__Folder` | Instead of a mail server: every mail is written in this folder as a file |
| `DataFolder` | Another place for the folder `data`. Only as an environment variable or on the command line |
| `Setup__Code` | A setup code of your own instead of a random one, at least 12 letters and digits |
| `Setup__AdminEmail`, `Setup__AdminPassword`, `Setup__GarageName` | Setup without a browser: the garage is ready after the first start |
| `Setup__LoadCatalogue`, `Setup__LoadDemoCustomers` | For such a setup: `false` leaves out the list of brands and models, `true` adds a few made-up customers |

### Another database server with Docker

`compose.yaml` says where the database is and wins over `.env`, so `Database__Host` there does nothing. For a PostgreSQL server of your own write the whole
connection in `.env`, in one line:

```
Database__ConnectionString=Host=db.example.com;Database=garagebuddy;Username=garagebuddy;Password=its-password;SSL Mode=VerifyFull
```

The database from `compose.yaml` stays beside it, empty.

### Mail

Any mail server works, also one of a service. With the usual port 587 only these differ:

| | `Mail__Host` | `Mail__User` | `Mail__Password` |
| --- | --- | --- | --- |
| SendGrid | `smtp.sendgrid.net` | the word `apikey` | an API key |
| Brevo | `smtp-relay.brevo.com` | the login from its page for SMTP | an SMTP key |
| Gmail | `smtp.gmail.com` | your address | an app password, not the usual one |

`Mail__From` has to be an address that the service allows you to send from. Microsoft 365 no longer accepts a password by default.

To see the mails before you have a mail server, start the program with a mail box that takes every mail and delivers none:

```bash
docker compose -f compose.yaml -f tests/compose.testmail.yaml up -d
```

The mails are on <http://localhost:8025>, only on this machine. The way back is `docker compose up -d --remove-orphans`.
Without Docker set `Mail__Folder` to a folder: every mail is written there as a file that any mail program opens.

## On the internet

Put a reverse proxy with https in front of the program. [Caddy](https://caddyserver.com) needs only this and gets a certificate by itself:

```
garage.example.com {
    reverse_proxy localhost:8080
}
```

If Caddy and Docker are on the same server, the file `.env` is:

```
GARAGEBUDDY_PORT=127.0.0.1:8080
Site__PublicUrl=https://garage.example.com
Site__TrustedProxies__0=172.16.0.0/12
```

- The first line closes the way around the proxy: nobody outside the server can reach the program directly.
- With an https address the cookies are never sent without encryption, so the login works only through the proxy.
- The last line says whom to believe about the address of the visitor. Here it is the network of Docker, which is safe only together with the first line.
  In any other case write the exact address of the proxy. Without this setting everybody looks like one visitor and the limit for wrong passwords is shared by all.
  When it is missing or wrong, the log says from which address the proxy comes.

## A new version

Make a backup first. The way back to the old version is through it: an old program refuses a database that a newer one has changed.

```bash
git pull
docker compose up -d --build
```

The database is updated on start. If you prefer to do it yourself, set `Database__MigrateOnStart` to `false` and run
`docker compose run --rm app migrate`, or `dotnet GarageBuddy.Web.dll migrate` without Docker.

## Backup and restore

```bash
docker compose exec database pg_dump -U postgres -Fc -f /tmp/garage.dump garagebuddy
docker compose cp database:/tmp/garage.dump ..
docker compose exec database rm /tmp/garage.dump
```

The copy is in the folder above `GarageBuddy`. Everything about your customers is in it, so keep it on another machine and not in a public place.

To restore, on the same or on a new machine where the garage has been started once:

```bash
docker compose stop app
docker compose cp ../garage.dump database:/tmp/garage.dump
docker compose exec database pg_restore -U postgres --clean --if-exists -d garagebuddy /tmp/garage.dump
docker compose exec database rm /tmp/garage.dump
docker compose up -d
```

## When something does not work

- **The site asks for a setup code again.** The program does not see your database or your folder `data`. Nothing is lost, check the settings.
- **The program stops right after the start.** The last line of the log says why. When the database does not answer, it waits a minute and stops,
  and never opens the setup.
- **"The connection details cannot be read."** In a connection string a password with `;` in it has to be in quotes.
- **The mail for a new password does not come.** The reason is in the log: `docker compose logs app`.
- **Nobody remembers the password of the administrator and there is no mail server.** Run
  `docker compose exec app dotnet GarageBuddy.Web.dll reset-password you@example.com`. It prints a link that works for two hours.
- **The right password is refused.** After five wrong ones the account cannot be opened from the same place for ten minutes. From another network it can.
