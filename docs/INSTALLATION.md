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

The settings and the keys that sign the login cookies go to the folder `data`, and the backups to `backups`. Keep both when you install a new version.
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
| `Backup__Reminder` | `false` if you make backups in another way. Otherwise the pages warn when there are none |
| `Backup__Folder` | Where the backups are without Docker, otherwise the folder `backups` beside the program. With Docker it is `GARAGEBUDDY_BACKUPS`, see below |
| `Setup__Code` | A setup code of your own instead of a random one, at least 12 letters and digits |
| `Setup__AdminEmail`, `Setup__AdminPassword`, `Setup__GarageName` | Setup without a browser: the garage is ready after the first start |
| `Setup__LoadCatalogue`, `Setup__LoadDemoCustomers` | For such a setup: `false` leaves out the list of brands and models, `true` adds a few made-up customers |

### Another database server with Docker

`compose.yaml` says where the database is and wins over `.env`, so `Database__Host` there does nothing. For a PostgreSQL server of your own write the whole
connection in `.env`, in one line. The server has to be of version 18, like the tools for the backups in the image:

```
Database__ConnectionString=Host=db.example.com;Database=garagebuddy;Username=garagebuddy;Password=its-password;SSL Mode=VerifyFull
```

The daily backups go on if this user may create databases. The database from `compose.yaml` stays beside it, empty.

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

```bash
git pull
docker compose pull database
docker compose build --pull
docker compose up -d --wait
```

The database is updated on start. Before that the program makes a backup of it. If the backup fails, nothing is changed and `docker compose logs app` says why.
The images of the old version stay on the disk without a name. `docker image prune` removes them.

To go back, for example after an upgrade that has failed, put the previous version in place and restore the backup from before the upgrade.
Instead of `v0.1.0` write the version that you had:

```bash
docker compose stop app
git checkout v0.1.0
docker compose build
docker compose run --rm backup restore
docker compose run --rm backup restore before-upgrade-20261227182029_DeactivatedAccounts.dump
docker compose up -d --wait
```

The first `restore` only shows the backups. Take the one from the day of the upgrade whose name begins with `before-upgrade`. If there are several from that day,
take the oldest: the others were made when a part of the upgrade was already done. Without the restore the old program refuses the database, because a newer one has changed it.

If you prefer to update the database yourself, set `Database__MigrateOnStart` to `false` and run `docker compose run --rm app migrate`,
or `dotnet GarageBuddy.Web.dll migrate` without Docker. This command makes no backup, so have one of your own.

## Backup and restore

With Docker a backup of the database is made every day in the folder `backups` next to `compose.yaml`. A computer that is off at night makes it when it starts.
Each one is tried out at once by restoring it in a second database, which is then removed. The last thirty days are kept, and the first day of each month for a year.

One more by hand is made with this command. The program never removes it, and neither those that it makes before a restore or before an upgrade:

```bash
docker compose run --rm backup backup
```

- **Another disk.** Copies on the same disk are lost together with it. Write `GARAGEBUDDY_BACKUPS=/mnt/nas/garage` in `.env`, with a folder on another disk or in the network.
  Each garage needs a folder of its own. Everything about your customers is inside, so never use a public place.
  A network disk has to be connected before Docker starts. Otherwise the backups go to the local disk and all looks well.
  The page "Garage" shows how many there are and from when: suddenly only a few means that this has happened.
- **When it fails.** The page "Garage" says what is wrong at once, and after two days without a good backup every page tells those who manage the garage.
  `docker compose ps` shows `backup` as unhealthy, but it looks only every five minutes. `docker compose logs backup` says why.
- **What is not inside.** The file `.env` and the keys for the login cookies. Keep a copy of `.env` in a safe place. Without the keys people only log in again.
- **Copying the files on Linux.** Only `root` can read them. With `sudo chown $USER backups && chmod 700 backups` the next ones can be read by you too.

### Restore

The first command shows the backups, the second brings the garage back:

```bash
docker compose run --rm backup restore
docker compose run --rm backup restore garage-2026-12-27.dump
```

The site may go on working, but what is written in it during the restore is lost. The backup is first restored in a second database and takes the place of the real one only when it is ready, so a damaged file changes nothing.
Before every restore the garage as it is at that moment is kept in one more backup by hand, and the command says its name. To go back to the state before the restore,
restore that one. This works also after several restores in a row, because each has its own.

If it cannot be kept in a file, for example because the disk is full, the command says why and leaves it in the database `garagebuddy_before_restore`.
The program never removes this database, and while it is there, does not make another such restore. To bring that garage back:

```bash
docker compose stop app backup
docker compose exec database psql -U postgres -c "ALTER DATABASE garagebuddy RENAME TO garagebuddy_wrong"
docker compose exec database psql -U postgres -c "ALTER DATABASE garagebuddy_before_restore RENAME TO garagebuddy"
docker compose up -d --wait
```

When nobody needs it, `docker compose exec database dropdb -U postgres garagebuddy_before_restore` removes it.

### Moving to another machine

First run `docker compose down` on the old machine, so that two garages do not go on side by side.
Copy the whole folder, with `.env` and `backups`. On Linux do it with `sudo cp -a`, for example to a USB disk, and on the new machine with `sudo cp -a` again:
the backups belong to `root`, and an ordinary copy leaves them out. Then restore first and start afterwards:

```bash
docker compose build
docker compose run --rm backup restore garage-2026-12-27.dump
docker compose up -d --wait
```

If the garage was started before the restore, it shows the setup. `docker compose restart app` after the restore ends that.
The address of the site is not in the backup. If the garage sends mails, write it in `.env` as `Site__PublicUrl`.

### Without Docker

With PostgreSQL the same commands exist: `dotnet GarageBuddy.Web.dll backup`, `restore` and `backup every-day`, which has to run all the time next to the site.
They need `pg_dump` and `pg_restore` of the same version as the server in the `PATH`, and a database user who may create databases.

With SQL Server use the tools of the server and set `Backup__Reminder` to `false`. When a new version has to change the database, it stops and says so.
Make a backup and run the command `migrate`.

## When something does not work

- **The site asks for a setup code again.** The program does not see your database or your folder `data`. Nothing is lost, check the settings.
- **The program stops right after the start.** The last line of the log says why. When the database does not answer, it waits a minute and stops,
  and never opens the setup.
- **"The connection details cannot be read."** In a connection string a password with `;` in it has to be in quotes.
- **The mail for a new password does not come.** The reason is in the log: `docker compose logs app`.
- **Nobody remembers the password of the administrator and there is no mail server.** Run
  `docker compose exec app dotnet GarageBuddy.Web.dll reset-password you@example.com`. It prints a link that works for two hours.
- **The right password is refused.** After five wrong ones the account cannot be opened from the same place for ten minutes. From another network it can.
