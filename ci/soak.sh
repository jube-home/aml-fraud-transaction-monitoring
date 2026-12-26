#!/usr/bin/env bash
# The soak: one stack in the soak profile, a fixed-rate load through warm-up, steady, peak, recovery and drain, the
# platform's own counters collected read-only afterwards, and ci/soak.py's verdict on them. Writes everything to .ci/soak/.
#
#   ci/soak.sh          the soak
#   ci/soak.sh knee     find the knee instead: three minutes at each of SOAK_KNEE_RATES (default 25 50 100 150 200 300
#                       400 600 800), after the usual discarded warm-up, until the system stops keeping up, then recommend half the knee as SOAK_RATE.
#                       Run it on a quiet machine of the soak runner's shape; the result goes in .ci/soak/knee.md.
#
# SOAK_RATE (requests a second at nominal, default 100), SOAK_WARMUP, SOAK_STEADY, SOAK_PEAK, SOAK_RECOVERY, SOAK_DRAIN
# (seconds, default 240, 900, 180, 120, 420) shape the run. The peak runs at three times the nominal rate, the recovery at
# the nominal rate again. SOAK_HTTP_TIMEOUT_MS (default 500) is the load generator's client time-out. SOAK_GATE (report or
# enforce, default report) and SOAK_LEAK_GATE, SOAK_LATENCY_GATE, SOAK_DROPS_GATE, SOAK_CONNECTIONS_GATE (default report)
# are read by ci/soak.py. Needs ci/build.sh to have run (the application, Jube.LoadTest and the migrated snapshot).
#
# The drain is 420 seconds because Npgsql 10.0.3 (Jube.ResilientNpgsql, confirmed in its Npgsql.xml) closes idle pooled
# connections after Connection Idle Lifetime, default 300 seconds, pruned every Connection Pruning Interval, default 10
# seconds, and neither is set in the soak's connection string: 300 + 2 x 10 + margin is below 420, so the sessions left at the
# end of the drain are sessions something still holds. The idle lifetime goes in run.json as pool_idle_lifetime_s, read from
# the connection string and defaulting to 300.
#
# What it leaves in .ci/soak/ for the judges:
#   <phase>/ResponseTimeSample.csv, load.log, WriteLinesTpsSnapshot.txt   for warmup, steady, peak, recovery: every request a
#                       row, request identities unique across the phases (-txn-offset), the endpoint labelled invoke
#   memory.tsv          POST /api/SoakProbe/Collect at checkpoints Z (before warm-up), A (10 s after warm-up), S01.. (each
#                       steady minute, at 45 s past it), B (10 s after steady), R (10 s after recovery), C (end of drain);
#                       a bearer token lives 15 minutes, so every probe signs in first; a failed probe keeps its label
#                       with an error. No probe during the peak.
#   connections.tsv     pg_stat_activity every 10 seconds by application name and state, by a background sampler of
#                       application name jube-soak-sampler, plus the same rows at checkpoints Z and C with the label set
#   series.tsv          the collector's series, as before
#   extra.tsv, ledger.json, archived_ids.txt   the pool's own gauges by minute, and the request ledger (ci/soak-extra.sql)
#   stats.json          written last by ci/soak_report.py, win or lose: the run's figures as arrays for a page to draw from (a failure of
#                       the report warns and never fails the soak)
#   run.json            the shape of the run and of the machine, for the judges' calibration guard
# SOAK_PLANT_LEAK_BYTES (bytes per request, default 0) makes the run hold that much memory per nominal request through the
# probe's Retain route; SOAK_PLANT_CONNECTIONS (sessions a minute during steady, default 0) opens that many idle database
# sessions under the application's own name and never closes them. Both are the positive controls of the judges and make the
# run unfit to record.

set -euo pipefail

mode=${1:-soak}

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
configuration=${CI_CONFIGURATION:-Release}
rate=${SOAK_RATE:-100}
warmup=${SOAK_WARMUP:-240}
steady=${SOAK_STEADY:-900}
peak=${SOAK_PEAK:-180}
recovery=${SOAK_RECOVERY:-120}
drain=${SOAK_DRAIN:-420}
http_timeout=${SOAK_HTTP_TIMEOUT_MS:-500}
plant_leak=${SOAK_PLANT_LEAK_BYTES:-0}
plant_connections=${SOAK_PLANT_CONNECTIONS:-0}
peak_rate=$(( rate * 3 ))
stack=41
pg=jube-ci-pg-$stack
base=http://127.0.0.1:150$stack
out=$root/.ci/soak
loadtest=$root/Jube.LoadTest/bin/$configuration/net10.0/Jube.LoadTest.dll
cd "$root"

[[ -f "$loadtest" ]] || { echo "build first: $loadtest is missing" >&2; exit 1; }
rm -rf "$out"
mkdir -p "$out"

background=()

cleanup() {
  local pid
  for pid in ${background[@]+"${background[@]}"}; do
    kill "$pid" 2>/dev/null || true
  done
  ci/stack.sh down "$stack" >/dev/null 2>&1 || true
}
trap cleanup EXIT

CI_STACK_PROFILE=soak ci/stack.sh up "$stack"

connection_string=$(CI_STACK_PROFILE=soak ci/stack.sh env "$stack" | sed -n "s/^export ConnectionString='\(.*\)'\$/\1/p")
pool_max=$(sed -n 's/.*Maximum Pool Size=\([0-9]*\).*/\1/p' <<< "$connection_string")
pool_idle_lifetime=$(sed -n 's/.*Connection Idle Lifetime=\([0-9]*\).*/\1/p' <<< "$connection_string")
application_name=$(sed -n 's/.*Application Name=\([^;]*\);.*/\1/p' <<< "$connection_string")
pool_max=${pool_max:-100}
pool_idle_lifetime=${pool_idle_lifetime:-300}
application_name=${application_name:-}

pgsql() {
  docker exec -e PGAPPNAME=jube-soak-sampler -e PGOPTIONS="-c search_path=jube,public" "$pg" psql -U postgres -d jube "$@"
}

pgsql_script() {
  docker exec -i -e PGAPPNAME=jube-soak-sampler -e PGOPTIONS="-c search_path=jube,public" "$pg" psql -U postgres -d jube "$@"
}

now() { date -u +%Y-%m-%dT%H:%M:%S; }

password="Soak$(head -c 32 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | head -c 20)aA1!"
token=$(curl -sS -f -X POST "$base/api/Authentication/ByUserNamePassword" -H 'Content-Type: application/json' -H "Origin: $base" \
  -d "{\"userName\":\"Administrator\",\"password\":\"Administrator\",\"newPassword\":\"$password\",\"repeatNewPassword\":\"$password\"}" | jq -r .token)
administrator=$(pgsql -Atc "select \"Id\" from \"UserRegistry\" where \"Name\"='Administrator'")
apikey=$(curl -sS -f -X POST "$base/api/UserRegistryApiKey" -H "Authorization: Bearer $token" -H 'Content-Type: application/json' \
  -H "Origin: $base" -d "{\"userRegistryId\":$administrator,\"name\":\"soak\"}" | jq -r .apiKeyDisplay)
[[ -n "$apikey" && "$apikey" != null ]] || { echo "could not mint the soak API key" >&2; exit 1; }
model=$(grep -o 'api/invoke/EntityAnalysisModel/[0-9a-f-]*' "$root/.ci/state/app-$stack.log" | head -1 || true)
model=${model:-api/invoke/EntityAnalysisModel/90c425fd-101a-420b-91d1-cb7a24a969cc}
model_guid=${model##*/}

login() {
  curl -sS -f -m 30 -X POST "$base/api/Authentication/ByUserNamePassword" -H 'Content-Type: application/json' -H "Origin: $base" \
    -d "{\"userName\":\"Administrator\",\"password\":\"$password\"}" | jq -r .token
}

# A new key is refused until the API key cache picks it up, so the load waits for the key to be accepted rather than
# for a guessed interval: a load started early reports those refusals as the system's own errors. Every probe is counted,
# because the platform sees each of them and the ledger must account for them.
ledger_since=$(now)
key_accepted=0
key_refused=0
for attempt in $(seq 1 60); do
  code=$(curl -s -o /dev/null -w '%{http_code}' -X POST "$base/$model" -H "X-API-KEY: $apikey" \
    -H 'Content-Type: application/json' --data-binary @"$(dirname "$loadtest")/Mock.json")
  if [[ "$code" == 401 || "$code" == 403 ]]; then
    key_refused=$(( key_refused + 1 ))
    (( attempt == 60 )) && { echo "the soak API key was still refused (HTTP $code) after a minute" >&2; exit 1; }
    sleep 1
  else
    key_accepted=1
    break
  fi
done
echo "the soak API key is accepted (HTTP $code after $attempt attempt(s))"

txn_offset=0

set_phase() {
  printf '%s' "$1" > "$out/.phase.next"
  mv "$out/.phase.next" "$out/.phase"
}

load() {
  local phase=$1 rps=$2 seconds=$3 dispatched planned
  mkdir -p "$out/$phase"
  (
    cd "$out/$phase"
    dotnet "$loadtest" -uri "$base/$model" -apikey "$apikey" -rps "$rps" -duration "$seconds" \
      -template "$(dirname "$loadtest")/Mock.json" -response-sample-rate 1 -no-container-stats -no-host-stats \
      -label invoke -phase "$phase" -txn-offset "$txn_offset" -timeout "$http_timeout" \
      > load.log 2>&1
  )
  dispatched=$(awk -F: '$1 == "Dispatched" { print $2 + 0 }' "$out/$phase/load.log" 2>/dev/null || true)
  planned=$(( rps * seconds ))
  dispatched=${dispatched:-0}
  txn_offset=$(( txn_offset + (dispatched > planned ? dispatched : planned) ))
}

sessions() {
  pgsql -Atc "select count(*) from pg_stat_activity where datname = 'jube' and pid <> pg_backend_pid() and application_name <> 'jube-soak-sampler'"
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

sessions_sql=$(cat <<'SQL'
select to_char(statement_timestamp() at time zone 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'), coalesce(application_name, ''),
       coalesce(state, 'unknown'), count(*),
       round(coalesce(max(extract(epoch from statement_timestamp() - state_change)), 0)::numeric, 1),
       round(coalesce(max(extract(epoch from statement_timestamp() - xact_start)), 0)::numeric, 1),
       count(*) filter (where wait_event_type = 'Lock')
from pg_stat_activity
where datname = 'jube' and backend_type = 'client backend' and pid <> pg_backend_pid()
group by 2, 3
SQL
)

python3 ci/soak_record.py header memory > "$out/memory.tsv"
python3 ci/soak_record.py header connections > "$out/connections.tsv"

snapshot() {
  local label=$1 phase=$2
  pgsql -qAt -F $'\t' -c "$sessions_sql" 2>/dev/null | python3 ci/soak_record.py sessions "$phase" "$label" >> "$out/connections.tsv" || true
}

sample_sessions() {
  while :; do
    snapshot "" "$(cat "$out/.phase" 2>/dev/null || echo warmup)"
    sleep $(( 10 - $(date +%s) % 10 ))
  done
}

probe() {
  local label=$1 bearer status body="$out/.probe-$1.json"
  bearer=$(login 2>/dev/null || true)
  if [[ -z "$bearer" || "$bearer" == null ]]; then
    : > "$body"
    status="sign-in failed"
  else
    status=$(curl -s -m 30 -o "$body" -w '%{http_code}' -X POST "$base/api/SoakProbe/Collect" \
      -H "Authorization: Bearer $bearer" -H "Origin: $base" || true)
  fi
  python3 ci/soak_record.py probe "$label" "$status" "$body" >> "$out/memory.tsv"
  rm -f "$body"
}

steady_probes() {
  local minute
  for minute in $(seq 1 $(( steady / 60 ))); do
    sleep $(( minute == 1 ? 45 : 60 ))
    probe "$(printf 'S%02d' "$minute")"
  done
}

plant_leak_loop() {
  local bearer= signed_in=0 current
  while :; do
    current=$(date +%s)
    if (( current - signed_in > 600 )); then
      bearer=$(login 2>/dev/null || true)
      signed_in=$current
    fi
    curl -s -m 10 -o /dev/null -X POST "$base/api/SoakProbe/Retain?bytes=$(( rate * plant_leak ))" \
      -H "Authorization: Bearer $bearer" -H "Origin: $base" || true
    sleep 1
  done
}

plant_connections_loop() {
  local minute opened
  for minute in $(seq 1 $(( steady / 60 ))); do
    for opened in $(seq 1 "$plant_connections"); do
      docker exec -d -e PGAPPNAME="${application_name:-jube-app-soak}" "$pg" sh -c 'sleep 100000 | psql -U postgres -d jube -q' || true
    done
    sleep 60
  done
}

set_phase warmup
sample_sessions > /dev/null 2>&1 &
sampler=$!
background+=("$sampler")
snapshot Z warmup
probe Z
if (( plant_leak > 0 )); then
  plant_leak_loop > /dev/null 2>&1 &
  planter=$!
  background+=("$planter")
fi

started=$(now)
load warmup "$rate" "$warmup"
warmup_ended=$(now)
sleep 10
probe A
set_phase steady
steady_started=$(now)
steady_probes > /dev/null 2>&1 &
steady_prober=$!
background+=("$steady_prober")
if (( plant_connections > 0 )); then
  plant_connections_loop > /dev/null 2>&1 &
  background+=("$!")
fi
load steady "$rate" "$steady"
steady_ended=$(now)
set_phase peak
sessions_at_steady_end=$(sessions)
wait "$steady_prober" 2>/dev/null || true
sleep 10
probe B
load peak "$peak_rate" "$peak"
peak_ended=$(now)
[[ -z "${planter:-}" ]] || kill "$planter" 2>/dev/null || true
sessions_at_peak_end=$(sessions)
set_phase recovery
load recovery "$rate" "$recovery"
recovery_ended=$(now)
set_phase drain
drain_until=$(( $(date +%s) + drain ))
sleep 10
probe R
r_taken=$(now)
remaining=$(( drain_until - $(date +%s) ))
(( remaining > 0 )) && sleep "$remaining"
drained=$(now)
snapshot C drain
probe C
c_taken=$(now)
kill "$sampler" 2>/dev/null || true

idle_in_transaction=$(pgsql -Atc \
  "select count(*) from pg_stat_activity where state like 'idle in transaction%' and now() - state_change > interval '60 seconds'")
active_at_drain_end=$(pgsql -Atc \
  "select count(*) from pg_stat_activity where datname = 'jube' and state = 'active' and pid <> pg_backend_pid() and application_name <> 'jube-soak-sampler'")
max_connections=$(pgsql -Atc 'show max_connections')
reserved_connections=$(pgsql -Atc 'show superuser_reserved_connections')

sleep 65
upto=$(now)
{ echo 'SET default_transaction_read_only = on;'; cat ci/soak-collect.sql; } |
  pgsql_script -qAt -F $'\t' -v since="$started" -v upto="$upto" -v bucket='1 minute' > "$out/series.tsv"

if { echo 'SET default_transaction_read_only = on;'; cat ci/soak-extra.sql; } |
    pgsql_script -qAt -F $'\t' -v since="$ledger_since" -v upto="$upto" -v model_guid="$model_guid" > "$out/extra.raw" &&
    python3 ci/soak_record.py ledger "$out/extra.raw" "$out"; then
  rm -f "$out/extra.raw"
else
  echo "the request ledger could not be collected; the drops family will say so" >&2
fi

memory_gb() {
  local limit=${CI_MEMORY:-}
  if [[ "$limit" =~ ^([0-9]+)G$ ]]; then
    echo "${BASH_REMATCH[1]}"
  else
    awk '/^MemTotal:/ { gb = $2 / 1048576; print int((gb + 7.999) / 8) * 8 }' /proc/meminfo
  fi
}

if [[ -n "${CI_PIN:-}" ]]; then
  pin=$CI_PIN
elif [[ -n "${GITHUB_ACTIONS:-}" ]]; then
  pin=github
else
  pin=unpinned
fi
tree_state=clean
[[ -z "$(git status --porcelain 2>/dev/null)" ]] || tree_state=dirty

jq -n \
  --argjson rate "$rate" --argjson warmup "$warmup" --argjson steady "$steady" --argjson peak "$peak" \
  --argjson recovery "$recovery" --argjson drain "$drain" --argjson peak_rate "$peak_rate" \
  --arg started "$started" --arg warmup_ended "$warmup_ended" --arg steady_started "$steady_started" \
  --arg steady_ended "$steady_ended" --arg peak_ended "$peak_ended" --arg recovery_ended "$recovery_ended" \
  --arg drained "$drained" --arg r_taken "$r_taken" --arg c_taken "$c_taken" \
  --argjson sessions_at_steady_end "$sessions_at_steady_end" --argjson sessions_at_peak_end "$sessions_at_peak_end" \
  --argjson idle_in_transaction "$idle_in_transaction" --argjson active_at_drain_end "$active_at_drain_end" \
  --argjson max_connections "$max_connections" --argjson reserved "$reserved_connections" \
  --arg model "$model" --arg heap_limit "${CI_SOAK_HEAP_LIMIT:-0x100000000}" \
  --arg commit "$(git rev-parse HEAD 2>/dev/null || echo unknown)" --arg tree "$(git rev-parse 'HEAD^{tree}' 2>/dev/null || echo unknown)" \
  --arg tree_state "$tree_state" --argjson nproc "$(nproc)" --arg cpus "${CI_CPUSET:-all}" --arg pin "$pin" \
  --arg runner "${CI_RUNNER_LABEL:-${RUNNER_NAME:-unknown}}" --argjson memory_gb "$(memory_gb)" \
  --argjson http_timeout "$http_timeout" --argjson pool_max "$pool_max" --argjson idle_lifetime "$pool_idle_lifetime" \
  --arg application_name "$application_name" --argjson accepted "$key_accepted" --argjson refused "$key_refused" \
  --argjson plant_leak "$plant_leak" --argjson plant_connections "$plant_connections" \
  --arg gate "${SOAK_GATE:-report}" --arg leak_gate "${SOAK_LEAK_GATE:-report}" --arg latency_gate "${SOAK_LATENCY_GATE:-report}" \
  --arg drops_gate "${SOAK_DROPS_GATE:-report}" --arg connections_gate "${SOAK_CONNECTIONS_GATE:-report}" '
  {rate: $rate, warmup_seconds: $warmup, steady_seconds: $steady, peak_seconds: $peak, recovery_seconds: $recovery,
   drain_seconds: $drain, peak_rate: $peak_rate,
   started: $started, warmup_ended: $warmup_ended, steady_started: $steady_started, steady_ended: $steady_ended,
   peak_ended: $peak_ended, recovery_ended: $recovery_ended, drained: $drained,
   checkpoints: {R: $r_taken, C: $c_taken},
   sessions_at_steady_end: $sessions_at_steady_end, sessions_at_peak_end: $sessions_at_peak_end,
   idle_in_transaction_over_60s: $idle_in_transaction, active_at_drain_end: $active_at_drain_end,
   max_connections: $max_connections, superuser_reserved_connections: $reserved, model: $model, heap_limit: $heap_limit,
   commit: $commit, tree: $tree, tree_state: $tree_state, nproc: $nproc, cpus: $cpus, pin: $pin, runner: $runner,
   memory_gb: $memory_gb, http_timeout_ms: $http_timeout, pool_max: $pool_max, pool_idle_lifetime_s: $idle_lifetime,
   application_name: $application_name, key_probes: {accepted: $accepted, refused: $refused},
   pools: [{application_name: $application_name, processes: 1, max_pool_size: $pool_max}],
   planted_leak_bytes: $plant_leak, planted_connections: $plant_connections,
   gates: {soak: $gate, leak: $leak_gate, latency: $latency_gate, drops: $drops_gate, connections: $connections_gate}}' \
  > "$out/run.json"

cp "$root/.ci/state/app-$stack.log" "$out/app.log" 2>/dev/null || true
soak_status=0
python3 ci/soak.py "$out" ci/soak-thresholds.json || soak_status=$?
python3 ci/soak_report.py "$out" || echo "warning: the soak statistics could not be written to $out/stats.json" >&2
exit "$soak_status"
