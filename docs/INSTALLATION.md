# Installing GarageBuddy

There are two ways: with Docker, where one command starts everything, or as a program next to your own database server.
In both cases the rest is asked in the browser.

- [With Docker](#with-docker)
- [Without Docker](#without-docker)
- [On the internet](#on-the-internet)
- [A new version](#a-new-version)
- [When something does not work](#when-something-does-not-work)

All settings are in [Configuration](CONFIGURATION.md). How the data is kept safe and brought back is in [Backup](BACKUP.md).

## With Docker

You need [Docker](https://www.docker.com/get-started) 25 or newer with Compose 2.24 or newer, and [git](https://git-scm.com/downloads).

```bash
git clone https://github.com/dimitar-grigorov/GarageBuddy
cd GarageBuddy
docker compose up -d --build --wait
docker compose logs app
```

The first start takes a few minutes, because it builds the program. The last command shows the **setup code**. Open <http://localhost:8080>, enter the code,
then the name of the garage and your own e-mail and password. That is all: the database is created by itself and nobody has to invent a password for it.

From another computer or a phone write the address of this one, such as `http://192.168.1.20:8080`.

To use another port, write `GARAGEBUDDY_PORT=80` in a file `.env` next to `compose.yaml` and run `docker compose up -d --wait`.
The [other settings](CONFIGURATION.md) go to the same file.

### From a release, without git

**There is no release yet.** Until the first one, use the way above.

A release needs one file and builds nothing. Make a folder, download
[compose.yaml](https://github.com/dimitar-grigorov/GarageBuddy/releases/latest/download/compose.yaml) into it, and run there:

```bash
docker compose up -d --wait
docker compose logs app
```

The rest is the same as above. Where this guide says `git` or `docker compose build`, it also says what to do with a release.

### A second garage on the same computer

Make a new folder for it in the same way as for the first one: `git clone https://github.com/dimitar-grigorov/GarageBuddy second`, or a new download of `compose.yaml`.
Do not copy the first folder: the `backups` in it belong to the first garage, and the second one refuses to write there.

In the new folder write another name and another port in the file `.env`, before the first start:

```
COMPOSE_PROJECT_NAME=second
GARAGEBUDDY_PORT=8081
```

Without the name the second folder takes over the first garage.

## Without Docker

This way is for trying the program. For a real garage use [Docker](#with-docker), which keeps the program running and makes the backups by itself.

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) to build and run the program, and one of these database servers:

- PostgreSQL 18 or newer, recommended;
- SQL Server 2022 or newer, the free Express edition is enough.

In the folder with the source code:

```bash
dotnet publish src/GarageBuddy.Web -c Release -o publish
cd publish
dotnet GarageBuddy.Web.dll --urls http://localhost:8080
```

The setup code is in the window of the program. The setup asks for the address of the database server, a user and a password.
If the database does not exist, it is created, provided that the user is allowed to do so.

This address opens only on the same computer. For the local network write `--urls "http://*:8080"`.
The program stops with its window. To keep it running, and `backup every-day` [beside it](BACKUP.md#without-docker), is left to systemd on Linux
or to the Task Scheduler on Windows.

The program keeps its files beside itself: in `data` the settings and the keys that sign the login cookies, and in `backups` the backups, once you make some. Keep both when you install a new version.
The password of the database is in `data`, so on Windows only the account that started the program first, the system and the administrators can open it.
If another account starts it later, give that account rights on `data`.

A PostgreSQL server on another machine should be used only over an encrypted and verified connection. The setup in the browser does not ask for that,
so give a whole connection string with `SSL Mode=VerifyFull` in the setting [`Database__ConnectionString`](CONFIGURATION.md#all-settings).

## On the internet

Put a reverse proxy with https in front of the program: a server that takes the visitors and passes them on.
[Caddy](https://caddyserver.com) needs only this and gets a certificate by itself:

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

With a release download the new `compose.yaml` over the old one and run `docker compose pull` instead of the first three lines. Your settings are in `.env`, so nothing is lost.
Without Docker stop the program, run `git pull` and publish it again in the same folder: `data` and `backups` stay there.

The database is updated on start. With PostgreSQL the program makes a backup of it first. If that fails, nothing is changed and `docker compose logs app` says why.
With SQL Server it stops and asks for a backup of your own, see [Backup](BACKUP.md#without-docker).
The images of the old version stay on the disk without a name. `docker image prune` removes them.

### Going back

After an upgrade that has failed, put the previous version in place and restore the backup from before the upgrade. Instead of `v0.1.0` write the version that you had:

```bash
docker compose stop app
git checkout v0.1.0
docker compose build
docker compose run --rm backup restore
docker compose run --rm backup restore before-upgrade-20261229090454_Initial.dump
docker compose up -d --wait
```

With a release write `GARAGEBUDDY_VERSION=0.1.0` in `.env`, without the "v", instead of the lines with `git` and `build`.
Until the first release `git reflog` shows what you had: take the first word of the line below the last `pull`. Before the next upgrade run `git checkout main`.

The first `restore` only shows the backups. Take the one from the day of the upgrade whose name begins with `before-upgrade`. If there are several from that day,
take the oldest: the others were made when a part of the upgrade was already done. Without the restore the old program refuses the database, because a newer one has changed it.

### Updating the database yourself

Set `Database__MigrateOnStart` to `false`. When a new version needs changes in the database, the program stops and says so. Then run `docker compose run --rm app migrate`,
or `dotnet GarageBuddy.Web.dll migrate` without Docker. This command makes no backup, so have one of your own.

## When something does not work

- **The site asks for a setup code again.** The program does not see your database or your folder `data`. Nothing is lost, check the settings.
- **The program stops right after the start.** The last line of the log says why. When the database does not answer or refuses the password, it waits a minute and stops,
  and never opens the setup. If you chose the wrong database in the browser, correct the group `Database` in `data/settings.json`, or delete that group to be asked again.
- **"The connection details cannot be read."** In a connection string a password with `;` in it has to be in quotes.
- **The mail for a new password does not come.** The reason is in the log: `docker compose logs app`.
- **Nobody remembers the password of the administrator and there is no mail server.** Run
  `docker compose exec app dotnet GarageBuddy.Web.dll reset-password you@example.com`. It prints a link that works for two hours.
- **The right password is refused.** After fifty wrong ones the account is locked for ten minutes. A link for a new password opens it at once.
- **Something is wrong with the backups.** See [Backup](BACKUP.md#when-it-fails).
