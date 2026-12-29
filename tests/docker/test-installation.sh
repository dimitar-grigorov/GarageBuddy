#!/usr/bin/env bash
# Builds the image, installs it as the guide says and uses it like a person: setup, login, a forgotten password, a backup and a restore.
set -euo pipefail
cd "$(dirname "$0")/../.."

project=garagebuddy-installation-test
compose_options=(-f tests/docker/compose.testmail.yaml -f tests/docker/compose.installation.yaml)
source tests/docker/common.sh

site=http://localhost:18080
mails=http://localhost:18081/api/v1
email=admin@example.com

get() { curl --silent --show-error --fail --location --cookie "$work/cookies" --cookie-jar "$work/cookies" "$@"; }

# Opens a page, takes the hidden token of its form and sends the given fields. Prints the address where it ends.
submit() {
  local path=$1
  shift
  local token
  token=$(get "$site$path" | sed -n 's/.*name="__RequestVerificationToken" type="hidden" value="\([^"]*\)".*/\1/p' | head -1)
  local fields=(--data-urlencode "__RequestVerificationToken=$token")
  for field in "$@"; do fields+=(--data-urlencode "$field"); done
  get --output "$work/answer.html" --write-out '%{url_effective}' "${fields[@]}" "$site${form:-$path}"
}

ends_with() {
  if [[ $1 != *"$2" ]]; then
    echo "Expected to be at $2, but it is $1"
    sed 's/<[^>]*>//g' "$work/answer.html" | grep -v '^\s*$' | head -20
    return 1
  fi
}

log_in() {
  : > "$work/cookies"
  ends_with "$(submit /Account/Login "Email=$email" "Password=$1")" "$site/Admin"
  get --output /dev/null "$site/Admin/Vehicle"
}

compose build

step "It starts and asks for the setup code"
compose up --detach --no-build --wait
code=$(compose logs --no-log-prefix app | sed -n 's/.*enter this setup code: \([A-Z0-9-]*\).*/\1/p' | tail -1)
ends_with "$(form=/Setup/Code submit /Setup "code=$code")" /Setup/CreateGarage

step "The garage is set up and opens"
submit /Setup/CreateGarage "GarageName=Сервиз Проба" "Email=$email" "Password=lipa kamion reka 7" "ConfirmPassword=lipa kamion reka 7" "PublicUrl=$site" "LoadCatalogue=true" > /dev/null
wait_for curl --silent --fail "$site/health/ready"
log_in "lipa kamion reka 7"

step "A forgotten password is changed through the mail"
submit /Account/ForgotPassword "Email=$email" > /dev/null
wait_for sh -c "curl --silent '$mails/messages' | grep -q '$email'"
link=$(curl --silent --fail "$mails/message/latest" | sed -n 's/.*href=\\"\([^"]*\)\\".*/\1/p' | sed 's/\\u0026/\&/g; s/&amp;/\&/g')
: > "$work/cookies"
ends_with "$(form=/Account/ResetPassword submit "${link#"$site"}" "Email=$email" "Code=${link##*code=}" "Password=zelena kotva 19 mart" "ConfirmPassword=zelena kotva 19 mart")" /Account/Login
log_in "zelena kotva 19 mart"

step "A backup brings back what was changed after it, while the site works"
file=$(compose run --rm -T backup backup | sed -n 's|.*/\(garage-.*\.dump\)$|\1|p')
sql() { compose exec -T database psql -U postgres -d garagebuddy -Atc "$1"; }
sql "UPDATE settings.garages SET name = 'Changed'" > /dev/null
compose run --rm -T backup restore "$file"
[ "$(sql 'SELECT name FROM settings.garages')" = "Сервиз Проба" ]
wait_for curl --silent --fail "$site/health/ready"
log_in "zelena kotva 19 mart"

echo "Everything works."
