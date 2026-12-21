#!/usr/bin/env bash
# Compile once for the whole gate: the solution for the test shards, the published application (Vue included) for the
# ZAP image, the shard plan and the migrated database snapshot every stack restores from.
#
#   ci/build.sh
#
# Shard counts come from UNITS_SHARDS and PENTEST_SHARDS, the category filters from UNITS_FILTER and PENTEST_FILTER
# (the workflow defines both, so the CI category tripwire can read them). An existing .ci/timings.json balances the
# plan by measured duration.

set -euo pipefail

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
configuration=${CI_CONFIGURATION:-Release}
cd "$root"

: "${UNITS_FILTER:?UNITS_FILTER is not set}"
: "${PENTEST_FILTER:?PENTEST_FILTER is not set}"
units_shards=${UNITS_SHARDS:-12}
pentest_shards=${PENTEST_SHARDS:-2}

rm -rf .ci/shards .ci/snapshot .ci/publish
mkdir -p .ci

dotnet restore
dotnet build --no-restore -c "$configuration" -p:SkipClientBuild=true
dotnet publish Jube.App/Jube.App.csproj -c "$configuration" -o .ci/publish -p:UseAppHost=false
dotnet publish Jube.HealthCheck/Jube.HealthCheck.csproj -c "$configuration" -o .ci/publish/HealthCheck -p:UseAppHost=false

dotnet run ci/TestClasses.cs -- "Jube.Tests/bin/$configuration/net10.0/Jube.Tests.dll" .ci/classes.txt
python3 ci/shards.py plan .ci/classes.txt .ci/timings.json units-and-services "$units_shards" "$UNITS_FILTER" .ci/shards
python3 ci/shards.py plan .ci/classes.txt .ci/timings.json pen-test "$pentest_shards" "$PENTEST_FILTER" .ci/shards

ci/stack.sh down 0 >/dev/null
ci/stack.sh up 0
ci/stack.sh snapshot 0
ci/stack.sh down 0
