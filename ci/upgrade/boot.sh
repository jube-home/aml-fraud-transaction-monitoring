#!/bin/bash
# usage: boot.sh <appdir> <database> <httpport> <logfile> [engine:True|False] [migrate:True|False]
# Boots a built Jube.App (version 1 or version 2) against a database on the upgrade Postgres with the fixed test secrets of
# Jube.Tests/Migrations/UpgradeStates/client-manifest.json. Prints the pid. Environment: PGPORT_UPGRADE, PGPASSWORD_UPGRADE,
# RESP_UPGRADE (host:port), EXTRA_ENV (extra NAME=value pairs).
set -euo pipefail
APP=$1; DB=$2; PORT=$3; LOG=$4; ENGINE=${5:-False}; MIGRATE=${6:-True}
HERE=$(cd "$(dirname "$0")" && pwd)
MANIFEST="$HERE/../../Jube.Tests/Migrations/UpgradeStates/client-manifest.json"
secret() { python3 -c "import json,sys;print(json.load(open(sys.argv[1]))['secrets'][sys.argv[2]])" "$MANIFEST" "$1"; }
CS="Host=localhost;Port=${PGPORT_UPGRADE:-5621};Database=$DB;Username=postgres;Password=${PGPASSWORD_UPGRADE:-UpgradeTestOnly};Pooling=true;Minimum Pool Size=0;Maximum Pool Size=50;"
RESP=${RESP_UPGRADE:-localhost:6621}
cd "$APP"
env ConnectionString="$CS" MigrationConnectionString="$CS" ReportConnectionString="$CS" PurgeConnectionString="$CS" \
 RedisConnectionString="$RESP" RespConnectionString="$RESP" \
 JWTKey="$(secret JWTKey)" PasswordHashingKey="$(secret PasswordHashingKey)" ApiHmacKey="$(secret ApiHmacKey)" \
 ElementSymmetricEncryptionKey="$(secret ElementSymmetricEncryptionKey)" PreservationSalt="$(secret PreservationSalt)" \
 JWTValidIssuer="http://127.0.0.1:$PORT" JWTValidAudience="http://127.0.0.1:$PORT" \
 EnableEngine="$ENGINE" EnableMigration="$MIGRATE" EnableMockEndpoints=True WafEnabled=False EnableSanctionLoader=False \
 EnableAskJooby=False EnableOpenTelemetry=False EnableRagCorpusSync=False EnableFirstResponder=False EnableModelBenchmark=False \
 ${EXTRA_ENV:-} \
 ASPNETCORE_URLS="http://127.0.0.1:$PORT" nohup dotnet Jube.App.dll > "$LOG" 2>&1 &
echo $!
