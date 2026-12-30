#!/usr/bin/env bash
# The journeys: the Playwright stack suite (Jube.App/Vue/e2e-stack) walked through a real browser against one stack in
# the journeys profile, with the engine, the process engine and the mock endpoints on. Writes everything to
# .ci/journeys/.
#
#   ci/journeys.sh [playwright arguments]
#
# CI_CPUSET (for example 1,3,5,7) pins the stack's containers, Jube.App and the browser to those processors, which is
# how a four processor runner is stood in for on a larger machine. Arguments go to Playwright in the first pass only, so
# one specification can be repeated: CI_CPUSET=0-3 ci/journeys.sh caseChaos.spec.ts --repeat-each 5. The live pass
# always asks every example chat.
#
# Jube.App listens on JOURNEYS_PORT (default 5001), because the seeded demonstration hooks and the mock endpoint
# defaults all name http://localhost:5001: the held payment journey releases through the mock bank at that address.
#
# With ASKJOOBY_API_KEY in the environment a second, live pass follows: the stack is restored afresh with Ask Jooby on
# against that inference backend (see the journeys profile of ci/stack.sh for the endpoint and model variables) and
# the example chats of e2e-stack/askJoobyExamples.ts are asked through the chat, each retried twice because a model
# is not deterministic. Without the key the live pass is not run and the summary says so. The key is never written.
# Needs ci/build.sh to have run (the published application with its client in .ci/publish, and the migrated snapshot).

set -euo pipefail

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
stack=42
port=${JOURNEYS_PORT:-5001}
out=$root/.ci/journeys
publish=$root/.ci/publish
cd "$root"

[[ -f "$publish/Jube.App.dll" && -f "$publish/wwwroot/index.html" ]] || { echo "build first: $publish has no published application with its client" >&2; exit 1; }
rm -rf "$out"
mkdir -p "$out"

cleanup() {
  [[ -f "$out/app.log" ]] || cp "$root/.ci/state/app-$stack.log" "$out/app.log" 2>/dev/null || true
  CI_STACK_PROFILE=journeys CI_STACK_APP_PORT="$port" "$root/ci/stack.sh" down "$stack" >/dev/null 2>&1 || true
}
trap cleanup EXIT

up() {
  CI_STACK_PROFILE=journeys CI_STACK_APP_PORT="$port" CI_STACK_APP_DIR="$publish" "$root/ci/stack.sh" up "$stack"
}

counts() {
  sed 's/\x1b\[[0-9;]*m//g' "$1" | grep -E '^ +[0-9]+ (passed|failed|flaky|skipped|did not run)' | paste -sd, | sed 's/  */ /g; s/^ //'
}

failures() {
  sed 's/\x1b\[[0-9;]*m//g' "$1" | grep -E "^ +[0-9]+\) \[$2\]" | sed 's/^ *[0-9]*) /- /' | sort -u
}

pinned=()
[[ -z "${CI_CPUSET:-}" ]] || pinned=(taskset -c "$CI_CPUSET")

ASKJOOBY_API_KEY='' up

password="Journeys$(head -c 32 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | tr -s 'A-Za-z0-9' | head -c 20)aA1!"

cd "$root/Jube.App/Vue"
[[ -d node_modules && -z ${LOCAL_CI_PINNED:-} ]] || npm ci
npx playwright install chromium >/dev/null

status=0
JUBE_STACK_PASSWORD="$password" JUBE_STACK_BASE_URL="http://127.0.0.1:$port" JUBE_STACK_OUTPUT="$out/test-results" \
  ${pinned[@]+"${pinned[@]}"} npx playwright test -c playwright.config.stack.ts "$@" 2>&1 | tee "$out/journeys.log" || status=$?

{
  echo "Playwright journeys against a running stack: $(counts "$out/journeys.log")."
  (( status == 0 )) || { echo; failures "$out/journeys.log" stack; }
} > "$out/summary.md"

if [[ -n "${ASKJOOBY_API_KEY:-}" ]]; then
  cp "$root/.ci/state/app-$stack.log" "$out/app.log" 2>/dev/null || true
  CI_STACK_PROFILE=journeys CI_STACK_APP_PORT="$port" "$root/ci/stack.sh" down "$stack" >/dev/null
  up
  live=0
  JUBE_STACK_LIVE=true JUBE_STACK_PASSWORD="$password" JUBE_STACK_BASE_URL="http://127.0.0.1:$port" \
    JUBE_STACK_OUTPUT="$out/test-results-live" \
    ${pinned[@]+"${pinned[@]}"} npx playwright test -c playwright.config.stack.ts 2>&1 | tee "$out/live.log" || live=$?
  cp "$root/.ci/state/app-$stack.log" "$out/app-live.log" 2>/dev/null || true
  {
    echo
    echo "Example chats against the inference backend, Ask Jooby on: $(counts "$out/live.log")."
    (( live == 0 )) || { echo; failures "$out/live.log" live; }
  } >> "$out/summary.md"
  (( live == 0 )) || status=$live
else
  printf '\nExample chats against the inference backend: not run, no ASKJOOBY_API_KEY was given.\n' >> "$out/summary.md"
fi

cat "$out/summary.md"
exit "$status"
