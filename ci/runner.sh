#!/usr/bin/env bash
# Run several planned shards side by side on this machine, each on a stack of its own.
#
#   ci/runner.sh <suite> <first shard> <count>
#
# Shards first .. first+count-1 run on stacks 1..count. Fails if any shard fails, after all of them finish.

set -uo pipefail

suite=${1:?suite}
first=${2:?first shard}
count=${3:?shards on this machine}
root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)

cleanup() {
  for stack in $(seq 1 "$count"); do "$root/ci/stack.sh" down "$stack" >/dev/null 2>&1 || true; done
}
trap cleanup EXIT

pids=()
for stack in $(seq 1 "$count"); do
  "$root/ci/stack.sh" up "$stack" &
  pids+=($!)
done
for pid in "${pids[@]}"; do
  wait "$pid" || { echo "a stack failed to start" >&2; exit 1; }
done

pids=()
for stack in $(seq 1 "$count"); do
  shard=$(( first + stack - 1 ))
  "$root/ci/shard.sh" "$suite" "$shard" "$stack" &
  pids+=($!)
done

failed=0
for pid in "${pids[@]}"; do
  wait "$pid" || failed=1
done
exit $failed
