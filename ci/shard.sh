#!/usr/bin/env bash
# Run one planned shard against one stack, then retry only the tests that failed, once, the way the old gate did.
#
#   ci/shard.sh <suite> <shard> <stack>
#
# Reads the filter from .ci/shards/<suite>-<shard>.filter, writes results to .ci/results/<suite>-<shard>/ and the
# output to .ci/results/<suite>-<shard>.log. The PenTest suite also gets RespConnectionString, which the platform
# audit tests in the other suite must not see.

set -uo pipefail

suite=${1:?suite}
shard=${2:?shard number}
stack=${3:?stack number}

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
configuration=${CI_CONFIGURATION:-Release}
filter_file=$root/.ci/shards/$suite-$shard.filter
results=$root/.ci/results/$suite-$shard
log=$root/.ci/results/$suite-$shard.log
assembly=$root/Jube.Tests/bin/$configuration/net10.0/Jube.Tests.dll

[[ -f "$filter_file" ]] || { echo "no plan for $suite shard $shard at $filter_file" >&2; exit 2; }
mkdir -p "$results"

eval "$("$root/ci/stack.sh" env "$stack")"
if [[ "$suite" == pen-test ]]; then
  export RespConnectionString=${JubeTestRespConnectionString%%,*}
fi

cd "$root"
started=$(date +%s)
dotnet test "$assembly" \
  --filter "$(cat "$filter_file")" \
  --logger "trx;LogFileName=first-run.trx" --results-directory "$results" > "$log" 2>&1
status=$?

if [[ $status -ne 0 ]]; then
  if [[ ! -f "$results/first-run.trx" ]]; then
    echo "$suite shard $shard: the run failed without recording results" >&2
    tail -60 "$log" >&2
    exit 1
  fi
  count=$(python3 "$root/ci/shards.py" failed "$results/first-run.trx" "$results/failed.txt")
  if [[ "$count" == 0 ]]; then
    echo "$suite shard $shard: the run failed with no failed test recorded" >&2
    tail -60 "$log" >&2
    exit 1
  fi
  echo "$suite shard $shard: retrying $count failed test(s)"
  retry_filter=$(awk 'NR>1{printf "|"} {printf "FullyQualifiedName=%s", $0}' "$results/failed.txt")
  dotnet test "$assembly" --filter "$retry_filter" \
    --logger "trx;LogFileName=retry-run.trx" --results-directory "$results" >> "$log" 2>&1
  status=$?
  if [[ -f "$results/retry-run.trx" ]]; then
    flaky=$(python3 "$root/ci/shards.py" recovered "$results/first-run.trx" "$results/retry-run.trx" "$results/flaky.txt")
    if [[ "$flaky" != 0 ]]; then
      echo "$suite shard $shard: $flaky test(s) failed and then passed on the retry, which are flaky:"
      sed 's/^/  /' "$results/flaky.txt"
      while IFS= read -r name; do echo "::warning title=Flaky test::$name failed, then passed on the retry"; done < "$results/flaky.txt"
    fi
  fi
  if [[ $status -ne 0 && -f "$results/retry-run.trx" ]]; then
    python3 "$root/ci/shards.py" failed "$results/retry-run.trx" "$results/still-failed.txt" > /dev/null
    echo "$suite shard $shard: still failing after the retry:"
    sed 's/^/  /' "$results/still-failed.txt"
    grep -E -A8 '^\s+Failed ' "$log" | tail -150
  fi
fi

echo "$suite shard $shard on stack $stack: exit $status after $(( ($(date +%s) - started) / 60 )) minutes"
grep -E '^(Passed!|Failed!)|Total tests' "$log" | tail -4
exit $status
