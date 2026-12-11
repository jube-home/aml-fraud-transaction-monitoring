#!/usr/bin/env bash
# One isolated Postgres and RESP pair per stack number, so several test shards can run side by side on one machine.
#
#   ci/stack.sh up N        start stack N, restored from the migrated snapshot when one exists, otherwise migrated by
#                           booting the built Jube.App once; then Jube.App is left running on the stack as the mock
#                           endpoint host the ArchiveKey engine tests call through HttpAdaptationUrl
#   ci/stack.sh down N      remove stack N, its containers and its volumes, and stop its Jube.App
#   ci/stack.sh env N       print the environment a test process needs for stack N
#   ci/stack.sh snapshot N  stop stack N's Postgres cleanly and write the migrated data directory to the snapshot
#
# CI_STACK_PROFILE=soak starts the stack as the soak measures it: durable Postgres and RESP, the engine on, the compose
# file's garbage collector settings, a 4GB heap cap (CI_SOAK_HEAP_LIMIT) so a generation 2 collection happens within
# minutes, and the outside services off as the performance watch runs them. The default profile is for the test shards.
#
# Every host started from a stack, the tests' included, runs with configuration reloading off and polling file watchers: each inotify watcher takes an
# inotify instance, and several shards side by side exhaust the default limit of 128 on Linux.
# Stack N listens on Postgres 154NN, RESP 163NN and Jube.App 150NN. It never touches a container it did not create
# (every name starts jube-ci-) and never prunes anything. Same script locally and on the runner.

set -euo pipefail

command=${1:?up|down|env|snapshot}
number=${2:?stack number 0-49}
[[ "$number" =~ ^[0-9]+$ ]] && (( number < 50 )) || { echo "stack number must be 0-49" >&2; exit 2; }

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
state=${CI_STATE:-$root/.ci/state}
snapshot_dir=${CI_SNAPSHOT:-$root/.ci/snapshot}
configuration=${CI_CONFIGURATION:-Release}
profile=${CI_STACK_PROFILE:-tests}
image=$(awk '/^  postgres:/{f=1} f&&/image:/{gsub(/"/,"",$2); print $2; exit}' "$root/docker-compose.yml")
redis_image=$(awk '/^  resp:/{f=1} f&&/image:/{gsub(/"/,"",$2); print $2; exit}' "$root/docker-compose.yml")

printf -v padded '%02d' "$number"
pg=jube-ci-pg-$number
resp=jube-ci-resp-$number
volume=jube-ci-pg-$number
pg_port=154$padded
resp_port=163$padded
app_port=150$padded
app_pid=$state/app-$number.pid
app_log=$state/app-$number.log
password_file=$state/pg-password-$number

mkdir -p "$state"

connection_string() {
  echo "Host=localhost;Port=$pg_port;Database=jube;Search Path=jube,public;Username=postgres;Password=$(cat "$password_file");Pooling=true;Minimum Pool Size=0;Maximum Pool Size=100;"
}

key() {
  echo "jube-ci-stacks-$1-0123456789abcdefghijklmnopqrstuvwxyz"
}

stop_app() {
  if [[ -f "$app_pid" ]]; then
    kill "$(cat "$app_pid")" 2>/dev/null || true
    for _ in $(seq 1 30); do kill -0 "$(cat "$app_pid")" 2>/dev/null || break; sleep 1; done
    kill -9 "$(cat "$app_pid")" 2>/dev/null || true
    rm -f "$app_pid"
  fi
}

case "$command" in
  env)
    cat <<EOF
export JubeTestConnectionString='$(connection_string)'
export ConnectionString='$(connection_string)'
export JubeTestRespConnectionString='localhost:$resp_port,defaultDatabase=1'
export JWTKey='$(key jwt)'
export PasswordHashingKey='$(key hashing)'
export ApiHmacKey='$(key hmac)'
export HttpAdaptationUrl='http://localhost:$app_port'
export DOTNET_hostBuilder__reloadConfigOnChange=false
export DOTNET_USE_POLLING_FILE_WATCHER=true
EOF
    exit 0
    ;;
  down)
    stop_app
    docker rm -f -v "$pg" "$resp" >/dev/null 2>&1 || true
    docker volume rm "$volume" >/dev/null 2>&1 || true
    echo "stack $number down"
    exit 0
    ;;
  snapshot)
    stop_app
    docker stop -t 60 "$pg" >/dev/null
    mkdir -p "$snapshot_dir"
    docker run --rm -v "$volume":/data -v "$snapshot_dir":/out "$image" \
      tar -C /data -czf /out/pg-data.tgz .
    cp "$password_file" "$snapshot_dir/pg-password"
    docker start "$pg" >/dev/null
    ls -lh "$snapshot_dir"
    exit 0
    ;;
  up) ;;
  *) echo "unknown command $command" >&2; exit 2 ;;
esac

for port in $pg_port $resp_port $app_port; do
  if ss -ltnH | awk '{print $4}' | grep -qE "[:.]$port\$"; then
    echo "port $port is already in use; stack $number cannot start" >&2
    exit 1
  fi
done

app_dll=$root/Jube.App/bin/$configuration/net10.0/Jube.App.dll
[[ -f "$app_dll" ]] || { echo "build first: $app_dll is missing" >&2; exit 1; }

restored=false
docker volume create "$volume" >/dev/null
if [[ -f "$snapshot_dir/pg-data.tgz" ]]; then
  cp "$snapshot_dir/pg-password" "$password_file"
  docker run --rm -v "$volume":/data -v "$snapshot_dir":/in:ro "$image" tar -C /data -xzf /in/pg-data.tgz
  restored=true
else
  [[ -s "$password_file" ]] || head -c 24 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' > "$password_file"
fi

pg_flags=(-c shared_preload_libraries=pg_stat_statements -c pg_stat_statements.track=all -c max_connections=300
  -c shared_buffers=512MB -c max_wal_size=2GB)
redis_args='--save "" --appendonly no'
if [[ "$profile" == soak ]]; then
  redis_args='--appendonly yes --save "" --maxmemory 8gb --maxmemory-policy noeviction'
else
  pg_flags+=(-c fsync=off -c synchronous_commit=off -c full_page_writes=off)
fi

docker run -d --name "$pg" -e POSTGRES_PASSWORD="$(cat "$password_file")" -p "$pg_port:5432" \
  -v "$volume":/var/lib/postgresql/data "$image" "${pg_flags[@]}" >/dev/null
docker run -d --name "$resp" -p "$resp_port:6379" -e REDIS_ARGS="$redis_args" "$redis_image" >/dev/null

until docker exec "$pg" pg_isready -U postgres -q 2>/dev/null; do sleep 1; done
until docker exec "$pg" psql -U postgres -qtAc 'select 1' >/dev/null 2>&1; do sleep 1; done

if [[ "$restored" == false ]]; then
  docker exec "$pg" psql -U postgres -qtAc "select 1 from pg_database where datname='jube'" | grep -q 1 \
    || docker exec "$pg" psql -U postgres -qc 'CREATE DATABASE jube'
  docker exec "$pg" psql -U postgres -d jube -qc \
    'CREATE EXTENSION IF NOT EXISTS pg_stat_statements; CREATE EXTENSION IF NOT EXISTS vector; CREATE EXTENSION IF NOT EXISTS pg_trgm;'
fi

if [[ "$profile" == soak ]]; then
  app_env=(EnableEngine=True EnableMockEndpoints=True WafEnabled=False EnableAskJooby=False EnableOpenTelemetry=False
    EnableRagCorpusSync=False EnableSanctionLoaderChangePoll=False EnableSvirfd=False EnableUploadScanProbe=False
    EnableNotification=False DOTNET_gcServer=1 DOTNET_gcConcurrent=1 DOTNET_GCConserveMemory=4
    DOTNET_GCDynamicAdaptationMode=1 DOTNET_GCHeapHardLimit="${CI_SOAK_HEAP_LIMIT:-0x100000000}")
else
  app_env=(EnableEngine=False EnableAskJooby=False EnableProcess=False EnableRagCorpusSync=False EnableMockEndpoints=True
    EnableOpenTelemetry=False WafEnabled=False EnableUploadScan=False EnableSanctionLoader=False EnableSvirfd=False EnableExhaustiveInstanceDatasetUploadJobs=False EnableSanctionEntryImportJobs=False EnableCaseKeyJournalTagJobs=False EnableArchiveKeyReindex=False)
fi

stop_app
cs=$(connection_string)
(
  cd "$root/Jube.App"
  env ConnectionString="$cs" MigrationConnectionString="$cs" ReportConnectionString="$cs" PurgeConnectionString="$cs" \
    RespConnectionString="localhost:$resp_port" \
    JWTKey="$(key jwt)" PasswordHashingKey="$(key hashing)" ApiHmacKey="$(key hmac)" \
    JWTValidIssuer="http://localhost:$app_port" JWTValidAudience="http://localhost:$app_port" \
    DOTNET_hostBuilder__reloadConfigOnChange=false DOTNET_USE_POLLING_FILE_WATCHER=true "${app_env[@]}" Log4NetLogLevel=ERROR ASPNETCORE_URLS="http://127.0.0.1:$app_port" \
    nohup dotnet "$app_dll" > "$app_log" 2>&1 &
  echo $! > "$app_pid"
)

for _ in $(seq 1 360); do
  if ss -ltnH | awk '{print $4}' | grep -q "127.0.0.1:$app_port\$"; then
    echo "stack $number up (restored=$restored): Postgres $pg_port, RESP $resp_port, Jube.App $app_port"
    exit 0
  fi
  if ! kill -0 "$(cat "$app_pid")" 2>/dev/null; then
    echo "Jube.App exited before listening on stack $number" >&2
    tail -50 "$app_log" >&2
    exit 1
  fi
  sleep 2
done

echo "Jube.App did not listen on stack $number within twelve minutes" >&2
tail -50 "$app_log" >&2
exit 1
