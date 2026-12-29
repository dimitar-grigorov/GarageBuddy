# What the scripts here share. Before it is read, they set "project" and "compose_options", and go to the root of the repository.
# A trial runs under its own name and is removed at the end, so a garage on the same machine is not touched.

# Neither .env nor the image of that garage: an empty file of settings and a version of its own.
export GARAGEBUDDY_VERSION=$project
compose() { docker compose --env-file /dev/null -p "$project" -f compose.yaml "${compose_options[@]}" "$@" < /dev/null; }

# For the files of the script itself.
work=$(mktemp -d)

finish() {
  status=$?
  if [ $status -ne 0 ]; then
    echo "FAILED. The last lines of the logs:"
    compose logs --tail 40
  fi
  compose down --volumes > /dev/null 2>&1
  docker image rm "ghcr.io/dimitar-grigorov/garagebuddy:$GARAGEBUDDY_VERSION" > /dev/null 2>&1
  # Each of the three services builds the image, and two of them stay without a name.
  docker image prune --force --filter "label=com.docker.compose.project=$project" > /dev/null 2>&1
  rm -rf "$work"
  exit $status
}
trap finish EXIT

step() { echo "- $1"; }

# Tries for a minute and a half, because the backup service looks only once a minute.
wait_for() {
  for _ in $(seq 180); do
    if "$@" > /dev/null 2>&1; then return; fi
    sleep 0.5
  done
  echo "Waited in vain for: $*"
  return 1
}
