#!/usr/bin/env bash
# Everything that can go wrong with a backup, tried on the real image. The usual backup and restore are in smoke.sh.
# It runs under its own name and is removed at the end, so a garage on the same machine is not touched.
set -euo pipefail
cd "$(dirname "$0")/.."

# Neither .env nor the image of that garage: an empty file of settings and a version of its own.
export GARAGEBUDDY_VERSION=backup-test
compose() { docker compose --progress quiet --env-file /dev/null -p garagebuddy-backup-test -f compose.yaml -f tests/compose.backup.yaml "$@" < /dev/null; }

finish() {
  status=$?
  if [ $status -ne 0 ]; then
    echo "FAILED. The last lines of the logs:"
    compose logs --tail 20
  fi
  compose down --volumes > /dev/null 2>&1
  docker image rm "ghcr.io/dimitar-grigorov/garagebuddy:$GARAGEBUDDY_VERSION" > /dev/null 2>&1
  # Each of the three services builds the image, and two of them stay without a name.
  docker image prune --force --filter label=com.docker.compose.project=garagebuddy-backup-test > /dev/null 2>&1
  exit $status
}
trap finish EXIT

step() { echo "- $1"; }

# Tries for a minute and a half, because the service looks once a minute.
wait_for() {
  for _ in $(seq 180); do
    if "$@" > /dev/null 2>&1; then return; fi
    sleep 0.5
  done
  echo "Waited in vain for: $*"
  return 1
}

sql() { compose exec -T database psql -U postgres -d "${2:-garagebuddy}" -Atc "$1"; }
files() { compose exec -T database sh -c "$1"; }
finished() { files 'ls /backups/*.dump'; }
is_ready() { curl --silent --fail http://localhost:18082/health/ready; }
is_name() { [ "$(sql 'SELECT name FROM settings.garages')" = "$1" ]; }
is_healthy() { compose run --rm -T backup backup check; }
has_complained() { compose logs backup | grep "Something is wrong with the backups.*$1"; }

# The command has to fail, to say this and to leave nothing behind. Only a restore first keeps the garage as it is.
refuses() {
  local expected=$1 before after answer
  shift
  before=$(finished)
  if answer=$(compose run --rm -T backup "$@" 2>&1); then
    echo "It should have failed: $*"
    return 1
  fi
  after=$(finished)
  grep --quiet "$expected" <<< "$answer" || { echo "Expected \"$expected\", but it said: $answer"; return 1; }
  [ "$before" = "$after" ] || [ "$1" = restore ] || { echo "It left: $after"; return 1; }
  files '! test -e /backups/unfinished' && [ "$(sql "SELECT count(*) FROM pg_database WHERE datname LIKE '%_backup_check'")" = 0 ]
}

compose build

step "The backup of the day is made without asking"
compose up --detach --no-build --wait
wait_for is_ready
compose restart backup
wait_for files 'test -s /backups/garage-????-??-??.dump'
wait_for is_healthy
good=$(basename "$(finished)")

step "A folder with the backups of another computer is refused, and the service says so"
files 'mv /backups/belongs-to /backups/ours; echo another > /backups/belongs-to'
refuses "another computer" backup
compose restart backup
wait_for has_complained "another garage or another computer"
files 'mv /backups/ours /backups/belongs-to'
compose restart backup
wait_for is_healthy

step "Two at once: the second one is refused"
compose exec -T database psql -U postgres -c "SELECT pg_advisory_lock(hashtext('garagebuddy')), pg_sleep(6)" > /dev/null &
sleep 2
refuses "Another backup or restore is under way" backup
wait

step "A full disk: nothing looks like a backup, and it is said"
files 'dd if=/dev/zero of=/backups/full bs=1k 2> /dev/null || true'
refuses "The disk with the backups is full" backup

step "A garage that cannot be kept in a file stays in the database, and no other restore takes its place"
sql "UPDATE settings.garages SET name = 'Nowhere else'" > /dev/null
compose run --rm -T backup restore "$good"
is_name Backup
refuses "already holds a garage" restore "$good"
[ "$(sql 'SELECT name FROM settings.garages' garagebuddy_before_restore)" = "Nowhere else" ]
compose exec -T database dropdb -U postgres garagebuddy_before_restore
files 'rm /backups/full'

step "A damaged file is refused and the garage stays as it was"
files "head -c 60000 /backups/$good > /backups/half.dump"
refuses "could not read from input file" restore half.dump
is_name Backup
files 'rm /backups/half.dump /backups/*-by-hand.dump'

step "Backups from after today, made while the clock was wrong, do not take the place of the new ones"
files "for day in \$(seq 10 28); do touch /backups/garage-2099-01-\$day.dump /backups/garage-2099-02-\$day.dump; done; touch -d 2020-01-01 /backups/$good"
compose restart backup
wait_for files "test -n \"\$(find /backups/$good -mmin -5)\""
files 'rm /backups/garage-2099-*'

step "Killed in the middle: the next one cleans up"
compose exec -T database psql -U postgres -d garagebuddy -c "BEGIN; LOCK TABLE vehicles.vehicles; SELECT pg_sleep(8)" > /dev/null &
files "rm /backups/$good"
compose restart backup
wait_for files 'test -e /backups/unfinished'
compose kill backup
files '! ls /backups/*.dump 2> /dev/null'
wait
compose up --detach --no-build --wait backup
wait_for files "test -s /backups/$good && ! test -e /backups/unfinished"

step "Without a database the service says so, and goes on when it is back"
files "rm /backups/$good"
compose stop database
compose restart backup
wait_for has_complained "no connection"
if is_healthy; then echo "The last try has failed and nobody can see it."; exit 1; fi
compose start database
wait_for files "test -s /backups/$good"
wait_for is_healthy

step "A backup of the version before takes the place of a newer database"
sql "SET ROLE garagebuddy; CREATE SCHEMA repairs; CREATE TABLE repairs.repairs (vehicle_id uuid REFERENCES vehicles.vehicles (id));
     INSERT INTO \"__EFMigrationsHistory\" VALUES ('20990101000000_Newer', '99'); UPDATE settings.garages SET name = 'Newer'" > /dev/null
compose run --rm -T backup backup > /dev/null
refuses "from a newer version" restore "$(basename "$(files 'ls /backups/*by-hand.dump')")"
is_name Newer
compose run --rm -T backup restore "$good"
is_name Backup
[ "$(sql "SELECT to_regnamespace('repairs') IS NULL")" = t ]
wait_for is_ready

step "A restore never drops the database of another program"
compose stop app
compose exec -T database psql -U postgres -c "ALTER DATABASE garagebuddy RENAME TO ours" -c "CREATE DATABASE garagebuddy OWNER garagebuddy" > /dev/null
sql "CREATE TABLE theirs (id int)" > /dev/null
compose run --rm -T backup restore "$good"
[ "$(sql "SELECT to_regclass('theirs') IS NOT NULL" garagebuddy_before_restore)" = t ]
for name in garagebuddy_before_restore ours; do compose exec -T database dropdb -U postgres $name; done
compose start app
wait_for is_ready

step "A restore that somebody else holds up changes nothing"
compose exec -T database psql -U postgres -d garagebuddy -c "SELECT pg_sleep(20)" > /dev/null &
sleep 1
refuses "Somebody else is connected" restore "$good"
is_name Backup
wait

step "The wrong backup was restored: the garage from before it is in the newest one by hand"
sql "UPDATE settings.garages SET name = 'Right'" > /dev/null
compose run --rm -T backup restore "$good"
is_name Backup
compose run --rm -T backup restore "$(files 'ls /backups/*-by-hand.dump' | tail -1 | xargs basename)"
is_name Right
sql "UPDATE settings.garages SET name = 'Backup'" > /dev/null
wait_for is_ready

# With a single migration there is nothing before it to go back to.
if [ "$(sql 'SELECT count(*) FROM "__EFMigrationsHistory"')" -gt 1 ]; then
  step "An upgrade that fails leaves a backup from before it"
  sql 'DELETE FROM "__EFMigrationsHistory" WHERE "MigrationId" = (SELECT max("MigrationId") FROM "__EFMigrationsHistory")' > /dev/null
  compose restart app
  wait_for files 'test -s /data/before-upgrade-*.dump'
  compose stop app
fi

step "An empty machine: the garage is back before the first start"
compose rm --stop --force app database
docker volume rm garagebuddy-backup-test_database > /dev/null
compose run --rm -T backup restore "$good"
compose up --detach --no-build --wait app
wait_for is_ready
is_name Backup

echo "Everything works."
