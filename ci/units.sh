#!/usr/bin/env bash
# The unit tests of the Develop workflow: the Category=Unit tests of a Release build, with the processor share the pull
# request gate gives a shard, then one retry of only the tests that failed, the way ci/shard.sh does. The workflow and
# ci/local.sh develop both call this, so the two cannot differ.
#
#   ci/units.sh [results directory]     default TestResults; unit-tests.trx is the first run, retry-run.trx the retry
set -uo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
cd "$root"
results=${1:-TestResults}
assembly=Jube.Tests/bin/Release/net10.0/Jube.Tests.dll
filter='Category=Unit&FullyQualifiedName!~LegacyPageRedirectsTests'
export DOTNET_PROCESSOR_COUNT=5
mkdir -p "$results"

dotnet test "$assembly" --filter "$filter" --logger "trx;LogFileName=unit-tests.trx" --results-directory "$results"
status=$?
(( status == 0 )) && exit 0

if [[ ! -f "$results/unit-tests.trx" ]]; then
  echo "the unit tests did not produce a result file" >&2
  exit "$status"
fi
count=$(python3 ci/shards.py failed "$results/unit-tests.trx" "$results/failed.txt")
if (( count == 0 )); then
  exit "$status"
fi

echo "retrying $count failed test(s)"
retry_filter=$(awk 'NR>1{printf "|"} {printf "FullyQualifiedName=%s", $0}' "$results/failed.txt")
dotnet test "$assembly" --filter "$retry_filter" --logger "trx;LogFileName=retry-run.trx" --results-directory "$results"
status=$?
if [[ -f "$results/retry-run.trx" ]]; then
  flaky=$(python3 ci/shards.py recovered "$results/unit-tests.trx" "$results/retry-run.trx" "$results/flaky.txt")
  if (( flaky > 0 )); then
    echo "$flaky test(s) failed and then passed on the retry, which are flaky:"
    sed 's/^/  /' "$results/flaky.txt"
    while IFS= read -r name; do echo "::warning title=Flaky test::$name failed, then passed on the retry"; done < "$results/flaky.txt"
  fi
fi
if (( status != 0 )) && [[ -f "$results/retry-run.trx" ]]; then
  echo "still failing after the retry:"
  python3 ci/shards.py failed "$results/retry-run.trx" "$results/still-failed.txt" > /dev/null
  cat "$results/still-failed.txt"
fi
exit "$status"
