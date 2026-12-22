#!/usr/bin/env bash
# Wait for the jube container to report healthy. "unhealthy" mid-wait is normal while the boot migrates and holds
# /api/ready closed, so only a stopped container ends the wait early; a failure prints the disk, the container
# state and the stack logs so it says which of slow boot, crash and full disk it was.

set -uo pipefail

for i in $(seq 1 180); do
  status=$(docker inspect --format '{{.State.Health.Status}}' jube 2>/dev/null || echo starting)
  echo "attempt $i: $status"
  [[ "$status" == healthy ]] && exit 0
  if [[ "$(docker inspect --format '{{.State.Running}}' jube 2>/dev/null)" == false ]]; then
    echo "the jube container has stopped"
    break
  fi
  sleep 5
done

echo "jube did not become healthy"
df -h /
docker inspect --format '{{json .State}}' jube || true
docker compose logs --no-color --tail 300
exit 1
