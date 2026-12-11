#!/usr/bin/env bash
# The soak: one stack in the soak profile, a fixed-rate load through warm-up, steady, peak and drain, the platform's own
# counters collected read-only afterwards, and ci/soak.py's verdict on them. Writes everything to .ci/soak/.
#
#   ci/soak.sh          the soak
#   ci/soak.sh knee     find the knee instead: three minutes at each of SOAK_KNEE_RATES (default 25 50 100 150 200 300
#                       400 600 800), after the usual discarded warm-up, until the system stops keeping up, then recommend half the knee as SOAK_RATE.
#                       Run it on a quiet machine of the soak runner's shape; the result goes in .ci/soak/knee.md.
#
# SOAK_RATE (requests a second at nominal, default 100), SOAK_WARMUP, SOAK_STEADY, SOAK_PEAK, SOAK_DRAIN (seconds,
# default 240, 900, 180, 180) and SOAK_GATE (report or enforce, default report) shape the run. The peak runs at three
# times the nominal rate. Needs ci/build.sh to have run (the application, Jube.LoadTest and the migrated snapshot).

set -euo pipefail

mode=${1:-soak}

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
configuration=${CI_CONFIGURATION:-Release}
rate=${SOAK_RATE:-100}
warmup=${SOAK_WARMUP:-240}
steady=${SOAK_STEADY:-900}
peak=${SOAK_PEAK:-180}
drain=${SOAK_DRAIN:-180}
stack=41
pg=jube-ci-pg-$stack
base=http://127.0.0.1:150$stack
out=$root/.ci/soak
loadtest=$root/Jube.LoadTest/bin/$configuration/net10.0/Jube.LoadTest.dll
cd "$root"

[[ -f "$loadtest" ]] || { echo "build first: $loadtest is missing" >&2; exit 1; }
rm -rf "$out"
mkdir -p "$out"

cleanup() {
  ci/stack.sh down "$stack" >/dev/null 2>&1 || true
}
trap cleanup EXIT

CI_STACK_PROFILE=soak ci/stack.sh up "$stack"

password="Soak$(head -c 32 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | head -c 20)aA1!"
token=$(curl -sS -f -X POST "$base/api/Authentication/ByUserNamePassword" -H 'Content-Type: application/json' -H "Origin: $base" \
  -d "{\"userName\":\"Administrator\",\"password\":\"Administrator\",\"newPassword\":\"$password\",\"repeatNewPassword\":\"$password\"}" | jq -r .token)
administrator=$(docker exec -e PGOPTIONS="-c search_path=jube,public" "$pg" psql -U postgres -d jube -Atc "select \"Id\" from \"UserRegistry\" where \"Name\"='Administrator'")
apikey=$(curl -sS -f -X POST "$base/api/UserRegistryApiKey" -H "Authorization: Bearer $token" -H 'Content-Type: application/json' \
  -H "Origin: $base" -d "{\"userRegistryId\":$administrator,\"name\":\"soak\"}" | jq -r .apiKeyDisplay)
[[ -n "$apikey" && "$apikey" != null ]] || { echo "could not mint the soak API key" >&2; exit 1; }
model=$(grep -o 'api/invoke/EntityAnalysisModel/[0-9a-f-]*' "$root/.ci/state/app-$stack.log" | head -1 || true)
model=${model:-api/invoke/EntityAnalysisModel/90c425fd-101a-420b-91d1-cb7a24a969cc}

# A new key is refused until the API key cache picks it up, so the load waits for the key to be accepted rather than
# for a guessed interval: a load started early reports those refusals as the system's own errors.
for attempt in $(seq 1 60); do
  code=$(curl -s -o /dev/null -w '%{http_code}' -X POST "$base/$model" -H "X-API-KEY: $apikey" \
    -H 'Content-Type: application/json' --data-binary @"$(dirname "$loadtest")/Mock.json")
  [[ "$code" != 401 && "$code" != 403 ]] && break
  (( attempt == 60 )) && { echo "the soak API key was still refused (HTTP $code) after a minute" >&2; exit 1; }
  sleep 1
done
echo "the soak API key is accepted (HTTP $code after $attempt attempt(s))"

now() { date -u +%Y-%m-%dT%H:%M:%S; }

load() {
  local phase=$1 rps=$2 seconds=$3
  mkdir -p "$out/$phase"
  (
    cd "$out/$phase"
    dotnet "$loadtest" -uri "$base/$model" -apikey "$apikey" -rps "$rps" -duration "$seconds" \
      -template "$(dirname "$loadtest")/Mock.json" -response-sample-rate 1 -no-container-stats -no-host-stats \
      > load.log 2>&1
  )
}

sessions() {
  docker exec -e PGOPTIONS="-c search_path=jube,public" "$pg" psql -U postgres -d jube -Atc \
    "select count(*) from pg_stat_activity where datname = 'jube' and pid <> pg_backend_pid()"
}

if [[ "$mode" == knee ]]; then
  knee_rates=(${SOAK_KNEE_RATES:-25 50 100 150 200 300 400 600 800})
  load warmup "${knee_rates[0]}" "$warmup"
  for knee_rate in "${knee_rates[@]}"; do
    load "knee-$knee_rate" "$knee_rate" "${SOAK_KNEE_STEP:-180}"
    python3 ci/soak.py knee "$out" > "$out/knee.md" || break
  done
  cat "$out/knee.md"
  exit 0
fi

started=$(now)
load warmup "$rate" "$warmup"
steady_started=$(now)
load steady "$rate" "$steady"
steady_ended=$(now)
sessions_at_steady_end=$(sessions)
load peak "$(( rate * 3 ))" "$peak"
peak_ended=$(now)
sessions_at_peak_end=$(sessions)
sleep "$drain"
drained=$(now)

idle_in_transaction=$(docker exec -e PGOPTIONS="-c search_path=jube,public" "$pg" psql -U postgres -d jube -Atc \
  "select count(*) from pg_stat_activity where state like 'idle in transaction%' and now() - state_change > interval '60 seconds'")
active_at_drain_end=$(docker exec -e PGOPTIONS="-c search_path=jube,public" "$pg" psql -U postgres -d jube -Atc \
  "select count(*) from pg_stat_activity where datname = 'jube' and state = 'active' and pid <> pg_backend_pid()")
max_connections=$(docker exec -e PGOPTIONS="-c search_path=jube,public" "$pg" psql -U postgres -d jube -Atc 'show max_connections')

sleep 65
upto=$(now)
{ echo 'SET default_transaction_read_only = on;'; cat ci/soak-collect.sql; } |
  docker exec -i -e PGOPTIONS="-c search_path=jube,public" "$pg" psql -U postgres -d jube -qAt -F $'\t' \
    -v since="$started" -v upto="$upto" -v bucket='1 minute' > "$out/series.tsv"

cat > "$out/run.json" <<EOF
{
  "rate": $rate, "warmup_seconds": $warmup, "steady_seconds": $steady, "peak_seconds": $peak, "drain_seconds": $drain,
  "started": "$started", "steady_started": "$steady_started", "steady_ended": "$steady_ended",
  "peak_ended": "$peak_ended", "drained": "$drained",
  "sessions_at_steady_end": $sessions_at_steady_end, "sessions_at_peak_end": $sessions_at_peak_end,
  "idle_in_transaction_over_60s": $idle_in_transaction, "active_at_drain_end": $active_at_drain_end,
  "max_connections": $max_connections, "model": "$model", "heap_limit": "${CI_SOAK_HEAP_LIMIT:-0x100000000}"
}
EOF

cp "$root/.ci/state/app-$stack.log" "$out/app.log" 2>/dev/null || true
python3 ci/soak.py "$out" ci/soak-thresholds.json
