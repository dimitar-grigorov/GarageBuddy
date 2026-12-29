# Backup

With Docker a backup of the database is made every day in the folder `backups` next to `compose.yaml`. A computer that is off at night makes it when it starts.
Each one is tried out at once by restoring it in a second database, which is then removed. The last thirty days are kept, and the first day of each month for a year.

- [One more by hand](#one-more-by-hand)
- [Another disk](#another-disk)
- [When it fails](#when-it-fails)
- [What is not inside](#what-is-not-inside)
- [Restore](#restore)
- [Moving to another machine](#moving-to-another-machine)
- [Without Docker](#without-docker)

## One more by hand

```bash
docker compose run --rm backup backup
```

The program never removes such a backup, nor those that it makes before a restore or before an upgrade.

## Another disk

Copies on the same disk are lost together with it. Write `GARAGEBUDDY_BACKUPS=/mnt/nas/garage` in `.env`, with a folder on another disk or in the network,
and run `docker compose up -d --wait`.

- Each garage needs a folder of its own. Everything about your customers is inside, so never use a public place.
- A network disk has to be connected before Docker starts. Otherwise the backups go to the local disk and everything looks fine.
  The page "Garage" shows how many there are and from when: if there are suddenly only a few, this has happened.
- On Linux only `root` can read the files. After `sudo chown $USER backups && chmod 700 backups` you can read the backups made from then on, for example to copy them.

## When it fails

The page "Garage" says what is wrong at once, and after two days without a good backup every page tells those who manage the garage.
`docker compose logs backup` says why. `docker compose ps` shows `backup` as unhealthy, but it looks only every five minutes.

## What is not inside

The file `.env`, the address of the site and the keys for the login cookies. Keep a copy of `.env` in a safe place. Without the keys people only log in again.

## Restore

The first command shows the backups, the second brings the garage back:

```bash
docker compose run --rm backup restore
docker compose run --rm backup restore garage-2026-12-27.dump
```

The site may go on working, but what is written in it during the restore is lost. The backup is first restored in a second database and takes the place of the real one only when it is ready,
so a damaged file changes nothing.

Before every restore the garage as it is at that moment is kept in one more backup by hand, and the command says its name. To go back to the state before the restore,
restore that one. This also works after several restores in a row, because each has its own.

### When the current garage cannot be saved first

For example because the disk is full. Then the command says why and leaves that garage in the database `garagebuddy_before_restore`.
The program never removes this database, and does not make another such restore while it is there. To bring that garage back:

```bash
docker compose stop app backup
docker compose exec database psql -U postgres -c "ALTER DATABASE garagebuddy RENAME TO garagebuddy_wrong"
docker compose exec database psql -U postgres -c "ALTER DATABASE garagebuddy_before_restore RENAME TO garagebuddy"
docker compose up -d --wait
```

`docker compose exec database dropdb -U postgres garagebuddy_wrong` removes the other one when nobody needs it, or `garagebuddy_before_restore` if you did not bring it back.

## Moving to another machine

First run `docker compose down` on the old machine, so that two garages do not go on side by side.
Copy the whole folder, with `.env` and `backups`. On Linux do it with `sudo cp -a`, for example to a USB disk, and on the new machine with `sudo cp -a` again:
the backups belong to `root`, and an ordinary copy leaves them out. Then restore first and start afterwards:

```bash
docker compose build
docker compose run --rm backup restore garage-2026-12-27.dump
docker compose up -d --wait
```

With a release the first line is `docker compose pull`.

If the garage was started before the restore, it shows the setup. `docker compose restart app` after the restore ends that.
The address of the site is not in the backup. If the garage sends emails, write it in `.env` as `Site__PublicUrl`.

## Without Docker

With PostgreSQL the same commands exist: `dotnet GarageBuddy.Web.dll backup`, `restore` and `backup every-day`, which has to run next to the site
[all the time](INSTALLATION.md#without-docker). They need `pg_dump` and `pg_restore` of the same version as the server in the `PATH`, and a database user who may create databases.

With SQL Server use the tools of the server and set [`Backup__Reminder`](CONFIGURATION.md#all-settings) to `false`. When a new version has to change the database, it stops and says so.
Make a backup and run `dotnet GarageBuddy.Web.dll migrate`.
