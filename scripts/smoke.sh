#!/usr/bin/env bash
set -euo pipefail

repo=$(cd "$(dirname "$0")/.." && pwd)
project="iamalive-smoke-$$"
port="${IAMALIVE_PORT:-18110}"
base="http://127.0.0.1:$port"
compose=(docker compose --project-directory "$repo" -f "$repo/docker-compose.yml" -p "$project")

export IAMALIVE_PORT="$port"
export PUID="${PUID:-1234}"
export PGID="${PGID:-1234}"

cleanup() {
    "${compose[@]}" down --volumes --remove-orphans >/dev/null 2>&1 || true
}
trap cleanup EXIT

step() {
    printf '%-64s' "$1"
}

pass() {
    echo "ok"
}

fail() {
    echo "FAILED: $1"
    "${compose[@]}" logs --no-color | tail -40
    exit 1
}

wait_until_healthy() {
    for _ in $(seq 1 30); do
        [[ $(curl -s -o /dev/null -w '%{http_code}' "$base/health") == 200 ]] && return
        sleep 1
    done
    fail "the server did not answer within 30 seconds"
}

step "Start with docker compose up -d on a fresh volume"
"${compose[@]}" up -d --build --wait --quiet-pull >/dev/null 2>&1 || fail "compose up did not become healthy"
pass

step "Health answers ok with the version in VERSION"
health=$(curl -s "$base/health")
[[ $health == *'"status":"ok"'* && $health == *'"database":"ok"'* && $health == *"\"version\":\"$(cat "$repo/VERSION")\""* ]] || fail "$health"
pass

step "The server runs as the chosen user, not as root"
owner=$("${compose[@]}" exec -T iamalive stat -c %u:%g /proc/1)
[[ $owner == "$PUID:$PGID" ]] || fail "process 1 belongs to $owner"
pass

step "Everything but health is refused without signing in"
code=$(curl -s -o /dev/null -w '%{http_code}' "$base/api/v1/pages")
[[ $code == 401 ]] || fail "an API route answered $code"
pass

step "It answers again after a restart"
"${compose[@]}" restart >/dev/null 2>&1
wait_until_healthy
pass

step "A data folder it cannot write to is refused in plain words"
refusal=$(docker run --rm --read-only --tmpfs /data:ro --user "$PUID:$PGID" iamalive:local 2>&1) && fail "it started anyway"
[[ $refusal == *"cannot be written to"* ]] || fail "$refusal"
pass
