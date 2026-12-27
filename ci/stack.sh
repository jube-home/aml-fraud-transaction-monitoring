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
# minutes, and the outside services off as the performance watch runs them. It also switches on the soak probe
# (EnableSoakProbe, which no other profile sets) and names the application's database sessions jube-app-soak (Application
# Name in the connection string, which stays one pool), so that pg_stat_activity can tell them from the soak's own sessions. The default profile is for the test shards:
# its Jube.App is only the mock endpoint host, so every background job that has a switch is off, because a job left on
# claims the pending rows a test inserts and then drives itself, and the test fails now and then.
#
# CI_STACK_PROFILE=journeys starts the stack as a person meets it, for the Playwright journeys of ci/journeys.sh: the
# engine and the process engine on (a Fluxnova container of the stack's own, on the fluxnova schema of its database),
# the mock endpoints mapped. Ask Jooby is off unless ASKJOOBY_API_KEY is in the environment, in which case it is on
# against ASKJOOBY_API_ENDPOINT (an OpenAI compatible base address) with the models docker-compose.yml defaults to;
# the key goes to the application's environment only and is written nowhere. CI_STACK_APP_PORT moves Jube.App off 150NN, and CI_STACK_APP_DIR runs a
# published application (its Jube.App.dll beside its wwwroot) in place of the build output, which carries no client.
#
# CI_CPUSET (a processor list as taskset takes it, for example 0-3) pins the stack's containers and its Jube.App to
# those processors, so a stack can be run on as few as a runner has. It is checked before anything is created. With
# CI_MEMORY (for example 16G) every container is also given that as its memory limit, with no swap.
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
fluxnova_image=$(awk '/^  fluxnova:/{f=1} f&&/image:/{gsub(/"/,"",$2); print $2; exit}' "$root/docker-compose.yml")

printf -v padded '%02d' "$number"
pg=jube-ci-pg-$number
resp=jube-ci-resp-$number
volume=jube-ci-pg-$number
pg_port=154$padded
resp_port=163$padded
fluxnova=jube-ci-fluxnova-$number
fluxnova_port=158$padded
app_port=${CI_STACK_APP_PORT:-150$padded}
app_dir=${CI_STACK_APP_DIR:-}
app_pid=$state/app-$number.pid
app_log=$state/app-$number.log
password_file=$state/pg-password-$number

if [[ "$command" == up && -n "${CI_CPUSET:-}" ]]; then
  taskset -c "$CI_CPUSET" true 2>/dev/null || { echo "CI_CPUSET=$CI_CPUSET does not name processors of this machine ($(cat /sys/devices/system/cpu/online) are online)" >&2; exit 2; }
fi

cpus=()
pinned=()
if [[ -n "${CI_CPUSET:-}" ]]; then
  cpus=(--cpuset-cpus "$CI_CPUSET" --label "jube.ci.job=${CI_JOB:-}")
  pinned=(taskset -c "$CI_CPUSET")
  [[ -z "${CI_MEMORY:-}" ]] || cpus+=(--memory "$CI_MEMORY" --memory-swap "$CI_MEMORY")
fi

mkdir -p "$state"

connection_string() {
  local application_name=
  [[ "$profile" == soak ]] && application_name="Application Name=jube-app-soak;"
  echo "Host=localhost;Port=$pg_port;Database=jube;Search Path=jube,public;Username=postgres;Password=$(cat "$password_file");Timeout=60;Pooling=true;Minimum Pool Size=0;Maximum Pool Size=100;${application_name}"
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
export JubeTestRespConnectionString='localhost:$resp_port,defaultDatabase=1,syncTimeout=30000,asyncTimeout=30000'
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
    docker rm -f -v "$fluxnova" "$pg" "$resp" >/dev/null 2>&1 || true
    docker volume rm "$volume" >/dev/null 2>&1 || true
    echo "stack $number down"
    exit 0
    ;;
  snapshot)
    stop_app
    docker stop -t 60 "$pg" >/dev/null
    mkdir -p "$snapshot_dir"
    docker run --rm ${cpus[@]+"${cpus[@]}"} -v "$volume":/data -v "$snapshot_dir":/out "$image" \
      tar -C /data -czf /out/pg-data.tgz .
    cp "$password_file" "$snapshot_dir/pg-password"
    docker start "$pg" >/dev/null
    ls -lh "$snapshot_dir"
    exit 0
    ;;
  up) ;;
  *) echo "unknown command $command" >&2; exit 2 ;;
esac

ports=("$pg_port" "$resp_port" "$app_port")
[[ "$profile" == journeys ]] && ports+=("$fluxnova_port")
for port in "${ports[@]}"; do
  if ss -ltnH | awk '{print $4}' | grep -qE "[:.]$port\$"; then
    echo "port $port is already in use; stack $number cannot start" >&2
    exit 1
  fi
done

app_dll=${app_dir:-$root/Jube.App/bin/$configuration/net10.0}/Jube.App.dll
[[ -f "$app_dll" ]] || { echo "build first: $app_dll is missing" >&2; exit 1; }

restored=false
docker volume create "$volume" >/dev/null
if [[ -f "$snapshot_dir/pg-data.tgz" ]]; then
  cp "$snapshot_dir/pg-password" "$password_file"
  docker run --rm ${cpus[@]+"${cpus[@]}"} -v "$volume":/data -v "$snapshot_dir":/in:ro "$image" tar -C /data -xzf /in/pg-data.tgz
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

docker run -d ${cpus[@]+"${cpus[@]}"} --name "$pg" -e POSTGRES_PASSWORD="$(cat "$password_file")" -p "$pg_port:5432" \
  -v "$volume":/var/lib/postgresql/data "$image" "${pg_flags[@]}" >/dev/null
docker run -d ${cpus[@]+"${cpus[@]}"} --name "$resp" -p "$resp_port:6379" -e REDIS_ARGS="$redis_args" "$redis_image" >/dev/null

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
    EnableSoakProbe=True EnableNotification=False DOTNET_gcServer=1 DOTNET_gcConcurrent=1 DOTNET_GCConserveMemory=4
    DOTNET_GCDynamicAdaptationMode=1 DOTNET_GCHeapHardLimit="${CI_SOAK_HEAP_LIMIT:-0x100000000}")
elif [[ "$profile" == journeys ]]; then
  engine_password="Journeys_$(key engine | head -c 24)-1x"
  docker exec "$pg" psql -U postgres -d jube -qc 'CREATE SCHEMA IF NOT EXISTS fluxnova'
  docker run -d ${cpus[@]+"${cpus[@]}"} --name "$fluxnova" --add-host=host.docker.internal:host-gateway \
    -e SPRING_DATASOURCE_URL="jdbc:postgresql://host.docker.internal:$pg_port/jube?currentSchema=fluxnova" \
    -e SPRING_DATASOURCE_USERNAME=postgres -e SPRING_DATASOURCE_PASSWORD="$(cat "$password_file")" \
    -e SPRING_DATASOURCE_DRIVER_CLASS_NAME=org.postgresql.Driver -e SVC_PASSWORD="$engine_password" \
    -e JAVA_OPTS="-Xms128m -Xmx384m" \
    -v "$root/Jube.Process/engine/production.yml":/fluxnova/configuration/production.yml:ro \
    -p "127.0.0.1:$fluxnova_port:8080" --entrypoint /fluxnova/start.sh "$fluxnova_image" --rest --production >/dev/null
  for attempt in $(seq 1 90); do
    curl -s -f -o /dev/null -u "jubesvc:$engine_password" "http://127.0.0.1:$fluxnova_port/engine-rest/engine" && break
    (( attempt == 90 )) && { echo "the process engine of stack $number did not answer within three minutes" >&2; docker logs --tail 50 "$fluxnova" >&2; exit 1; }
    sleep 2
  done
  app_env=(EnableProcess=True ProcessEngineUrl="http://127.0.0.1:$fluxnova_port/engine-rest"
    ProcessEnginePassword="$engine_password" EnableServiceChangeStream=True EnableMockEndpoints=True WafEnabled=False
    EnableOpenTelemetry=False JUBE_HOOK_ALLOWED_HOSTS="127.0.0.1,localhost")
  if [[ -n "${ASKJOOBY_API_KEY:-}" ]]; then
    inference=${ASKJOOBY_API_ENDPOINT:-https://openrouter.ai/api/v1}
    app_env+=(EnableAskJooby=True EnableRagCorpusSync=True
      AskJoobyApiEndpoint="$inference" AskJoobyApiKey="$ASKJOOBY_API_KEY"
      AskJoobyModel="${ASKJOOBY_MODEL:-qwen/qwen3.8-27b}" AskJoobyThinkingDialect="${ASKJOOBY_THINKING_DIALECT:-4}"
      AskJoobyValidationApiEndpoint="$inference" AskJoobyValidationApiKey="$ASKJOOBY_API_KEY"
      AskJoobyValidationModel="${ASKJOOBY_VALIDATION_MODEL:-qwen/qwen3.8-27b}"
      AskJoobyAiAnalysisApiEndpoint="$inference" AskJoobyAiAnalysisApiKey="$ASKJOOBY_API_KEY"
      AskJoobyAiAnalysisModel="${ASKJOOBY_VALIDATION_MODEL:-qwen/qwen3.8-27b}"
      AskJoobyEmbeddingApiEndpoint="$inference" AskJoobyEmbeddingApiKey="$ASKJOOBY_API_KEY"
      AskJoobyEmbeddingModel="${ASKJOOBY_EMBEDDING_MODEL:-baai/bge-m3}"
      AskJoobyRerankerApiEndpoint="${ASKJOOBY_RERANKER_ENDPOINT:-$inference/rerank}" AskJoobyRerankerApiKey="$ASKJOOBY_API_KEY"
      AskJoobyRerankerModel="${ASKJOOBY_RERANKER_MODEL:-qwen/qwen3-reranker-0.6b}")
  else
    app_env+=(EnableAskJooby=False EnableRagCorpusSync=False)
  fi
else
  app_env=(EnableEngine=False EnableAskJooby=False EnableProcess=False EnableRagCorpusSync=False EnableMockEndpoints=True
    EnableOpenTelemetry=False WafEnabled=False EnableUploadScan=False EnableSanctionLoader=False EnableSvirfd=False EnableExhaustiveInstanceDatasetUploadJobs=False EnableSanctionEntryImportJobs=False EnableCaseKeyJournalTagJobs=False EnableFirstResponder=False EnableArchiveKeyReindex=False
    EnablePreservationOperationJobs=False EnableModelBenchmark=False EnableModelDriftMonitoring=False EnableCaseKeyJournalPeers=False
    EnableCaseSimilarity=False EnableCaseNarratives=False EnableCaseTriage=False EnableCaseTriageReplay=False
    EnableEntityRiskReview=False EnableModelGovernanceReview=False EnableGraphArchiveKeyIndex=False EnableGraphBuild=False
    EnableGraphHubs=False EnableGraphCommunities=False EnableGraphDistance=False EnableGraphPatterns=False
    EnableGraphEntityResolution=False EnableGraphRetention=False)
fi

stop_app
cs=$(connection_string)
(
  cd "${app_dir:-$root/Jube.App}"
  env ConnectionString="$cs" MigrationConnectionString="$cs" ReportConnectionString="$cs" PurgeConnectionString="$cs" \
    RespConnectionString="localhost:$resp_port" \
    JWTKey="$(key jwt)" PasswordHashingKey="$(key hashing)" ApiHmacKey="$(key hmac)" \
    JWTValidIssuer="http://localhost:$app_port" JWTValidAudience="http://localhost:$app_port" \
    DOTNET_hostBuilder__reloadConfigOnChange=false DOTNET_USE_POLLING_FILE_WATCHER=true "${app_env[@]}" Log4NetLogLevel=ERROR ASPNETCORE_URLS="http://127.0.0.1:$app_port" \
    nohup ${pinned[@]+"${pinned[@]}"} dotnet "$app_dll" > "$app_log" 2>&1 &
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
