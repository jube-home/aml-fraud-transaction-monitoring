#!/usr/bin/env bash
# Watch a pinned job while it runs, for ci/local.sh: every container the job starts (the stacks, the Redis of the
# Develop job, the ZAP container and the ZAP compose services) is looked at once, for the processors and the memory it was
# given, and every five seconds the memory of the job's scope and of those containers is added up and the highest sum kept.
#
#   ci/pin-watch.sh <job> <directory> <processors> <memory in GB>
#
# Only containers carrying the label jube.ci.job=<job> are followed. The memory counted is the working set (the charge of
# the cgroup less its inactive file cache, which the kernel gives back under pressure).
#
# Writes <directory>/<job>.containers, a line per container: name, processors, memory limit in bytes, ok or NOT-PINNED
# (a line WATCH-FAILED when the watcher could not see what it needs to), and <directory>/<job>.peak, the highest total
# in MB. It runs until it is stopped.

set -uo pipefail

job=${1:?job}
out=${2:?directory}
cpuset=${3:?processors}
limit=$(( ${4:?memory in GB} * 1073741824 ))
mkdir -p "$out"
containers=$out/$job.containers
peak=$out/$job.peak
ids=$out/$job.ids
: > "$containers"
: > "$ids"
echo 0 > "$peak"
scope=/sys/fs/cgroup$(sed -n 's/^0:://p' /proc/self/cgroup)
used() {
  local cgroup=$1 current inactive
  current=$(cat "$cgroup/memory.current" 2>/dev/null || echo 0)
  inactive=$(awk '$1 == "inactive_file" { print $2 }' "$cgroup/memory.stat" 2>/dev/null)
  echo $(( current - ${inactive:-0} ))
}

declare -A seen=()
highest=0

follow_events() {
  local since=$(date +%s) now
  while true; do
    now=$(date +%s)
    docker events --since "$since" --until "$(( now + 600 ))" --filter event=start --filter "label=jube.ci.job=$job" \
      --format '{{.ID}} {{index .Actor.Attributes "name"}} {{index .Actor.Attributes "com.docker.compose.project"}}' >> "$ids" 2>/dev/null
    since=$now
  done
}
follow_events &
events=$!
trap 'pkill -P "$events" 2>/dev/null; kill "$events" 2>/dev/null' EXIT
trap 'exit 0' TERM INT

last=$(date +%s)
while true; do
  now=$(date +%s)
  (( now - last <= 60 )) || { echo "WATCH-FAILED the machine was suspended for $(( now - last )) seconds" >> "$containers"; exit 1; }
  last=$now
  kill -0 "$events" 2>/dev/null || { echo "WATCH-FAILED docker events ended" >> "$containers"; exit 1; }
  total=$(used "$scope")
  while read -r id name project; do
    [[ -n ${id:-} ]] || continue
    if [[ -z ${seen[$id]:-} ]]; then
      if [[ -n $name ]]; then
        inspected=$(docker inspect -f '{{.HostConfig.CpusetCpus}}|{{.HostConfig.Memory}}' "$id" 2>/dev/null) || { echo "$name gone 0 NOT-INSPECTED" >> "$containers"; seen[$id]=skip; continue; }
        IFS='|' read -r cpus memory <<< "$inspected"
        status=NOT-PINNED
        [[ ${cpus:-} == "$cpuset" && ${memory:-0} -gt 0 && ${memory:-0} -le $limit ]] && status=ok
        echo "$name ${cpus:-none} ${memory:-0} $status" >> "$containers"
        seen[$id]=track
      else
        seen[$id]=skip
      fi
    fi
    if [[ ${seen[$id]} == track ]]; then
      if [[ -f /sys/fs/cgroup/system.slice/docker-$id.scope/memory.current ]]; then
        total=$(( total + $(used "/sys/fs/cgroup/system.slice/docker-$id.scope") ))
      elif docker inspect -f '{{.State.Running}}' "$id" 2>/dev/null | grep -q true; then
        echo "$id running 0 WATCH-FAILED no cgroup file" >> "$containers"
        seen[$id]=skip
      fi
    fi
  done < "$ids"
  total_mb=$(( total / 1048576 ))
  if (( total_mb > highest )); then
    highest=$total_mb
    echo "$highest" > "$peak"
  fi
  sleep 5
done
