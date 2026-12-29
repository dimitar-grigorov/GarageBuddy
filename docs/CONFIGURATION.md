# Configuration

GarageBuddy works without a single setting: what it has to know, the setup asks in the browser. This page is for the rest, such as a mail server, another port or another database server.
How to install the program is in [Installing GarageBuddy](INSTALLATION.md).

## How to give a setting

**With Docker** write it in a file `.env` next to `compose.yaml`, one on a line:

```
GARAGEBUDDY_PORT=80
Mail__Host=smtp.example.com
Mail__Password='a$password'
```

Put a value with `$` in it in single quotes. After a change run:

```bash
docker compose up -d --wait
```

It ends with an error when the site cannot start with the new settings, and `docker compose logs app` says why: the last line names the setting that is wrong.

**Without Docker** write it in `data/settings.json`, where the setup has left the database and the address of the site. What is before the two underscores becomes a group,
so `Mail__Host` is:

```json
{
  "Mail": {
    "Host": "smtp.example.com"
  }
}
```

Then start the program again. A setting can also be an environment variable (`Mail__Host`), a file in `/run/secrets` with the same name, or a word on the command line
(`--Mail:Host smtp.example.com`). When one is given in several places, the command line is the strongest, then the environment, then `/run/secrets` and last `data/settings.json`.

## Only with Docker

`compose.yaml` reads these itself, so they work only in `.env`:

| Setting | Without it | Meaning |
| --- | --- | --- |
| `GARAGEBUDDY_PORT` | `8080` | The port on which the site opens. `127.0.0.1:8080` opens it only to this machine. The log always says 8080, which is the port inside Docker |
| `GARAGEBUDDY_VERSION` | `latest` | Which published version to run, such as `0.1.0`. With `latest` you get the newest one with `docker compose pull` |
| `GARAGEBUDDY_BACKUPS` | `./backups` | The folder for the backups, see [Backup](BACKUP.md#another-disk) |
| `COMPOSE_PROJECT_NAME` | `garagebuddy` | Another name for a [second garage](INSTALLATION.md#a-second-garage-on-the-same-computer) on the same computer |

## All settings

| Setting | Without it | Meaning |
| --- | --- | --- |
| `Database__Provider` | `PostgreSql` | `PostgreSql` or `SqlServer` |
| `Database__Host`, `Database__Port` | the usual port of the server | Where the database server is. With Docker see [below](#another-database-server-with-docker) |
| `Database__Name` | `garagebuddy`, with SQL Server `GarageBuddy` | The name of the database |
| `Database__User`, `Database__Password` | | With SQL Server on Windows an empty user means the account under which the program runs |
| `Database__TrustServerCertificate` | `false` | `true` accepts a self-signed certificate of SQL Server. Only for a server of your own |
| `Database__ConnectionString` | | A whole connection string. Of the settings above only `Database__Provider` then counts |
| `Database__MigrateOnStart` | `true` | `false` if you want to [update the database yourself](INSTALLATION.md#updating-the-database-yourself) |
| `Site__PublicUrl` | what was entered in the setup | The address people type, with `http://` or `https://` in front. Links in mails are made from it, so without it no mail is sent |
| `Site__TrustedProxies__0` | | The address or the network of a reverse proxy in front of the program, see [On the internet](INSTALLATION.md#on-the-internet). For a second one `Site__TrustedProxies__1` |
| `Mail__Host`, `Mail__Port` | port `587` | The mail server for the link after a forgotten password |
| `Mail__User`, `Mail__Password` | | The login for it, if it asks for one |
| `Mail__From`, `Mail__FromName` | the name `GarageBuddy` | From whom the mails come. `Mail__From` is required when there is a `Mail__Host` |
| `Mail__AllowUnencrypted` | `false` | The connection to the mail server has to be encrypted, with a certificate that can be checked. `true` allows one without encryption when the server has none. Only for a mail server on the same machine, because anyone on the way can read such mails |
| `DataFolder` | `data` beside the program | Another place for the folder `data`. Only as an environment variable or on the command line. With Docker it stays as it is |
| `Backup__Reminder` | `true` | `false` if you make backups in another way. Otherwise the pages warn when there are none |
| `Backup__Folder` | `backups` beside the program | Where the backups are. With Docker it is `GARAGEBUDDY_BACKUPS` |
| `Setup__Code` | a new one with every start | A setup code of your own, at least 12 letters and digits |
| `Setup__AdminEmail`, `Setup__AdminPassword` | | Setup without a browser: with both of them the garage is ready after the first start |
| `Setup__GarageName` | `My garage` | For such a setup: the name of the garage |
| `Setup__LoadCatalogue` | `true` | For such a setup: `false` leaves out the list of brands and models |
| `Setup__LoadDemoCustomers` | `false` | For such a setup: `true` adds a few made-up customers |

## Another database server with Docker

`compose.yaml` says where the database is and wins over `.env`, so `Database__Host` there does nothing. For a PostgreSQL server of your own write the whole
connection in `.env`, in one line. The server has to be of version 18, like the tools for the backups in the image:

```
Database__ConnectionString=Host=db.example.com;Database=garagebuddy;Username=garagebuddy;Password=its-password;SSL Mode=VerifyFull
```

The daily backups go on if this user may create databases. The database from `compose.yaml` stays beside it, empty.

## Mail

Any mail server works, also one of a service. With the usual port 587 only these differ:

| | `Mail__Host` | `Mail__User` | `Mail__Password` |
| --- | --- | --- | --- |
| SendGrid | `smtp.sendgrid.net` | the word `apikey` | an API key |
| Brevo | `smtp-relay.brevo.com` | the login from its page for SMTP | an SMTP key |
| Gmail | `smtp.gmail.com` | your address | an app password, not the usual one |

`Mail__From` has to be an address that the service allows you to send from. A server that wants encryption from the first moment uses port 465, which works too.
Microsoft 365 no longer accepts a password by default.
