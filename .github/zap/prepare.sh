#!/usr/bin/env bash
# Start the stack ZAP scans, from images already built or loaded (nothing is built here), sign in, provision the
# two scan identities, and seed and split the live OpenAPI document into the pass documents.
# Leaves scan-identity.json (secrets: never uploaded) and zap-openapi-*.json in the working directory.
#
#   .github/zap/prepare.sh
#
# Needs the DockerCompose* variables docker-compose.yml reads, BaseUrl, and ZAP_APPLICATION_SHARDS (the number of
# application-<n> passes; default 1). clamav is not started: the upload scanner is switched off for the scan, and
# its signature download is minutes of nothing.

set -euo pipefail

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
compose=(docker compose -f "$root/docker-compose.yml" -f "$root/.github/zap/docker-compose.zap.yml")
[[ -z ${CI_COMPOSE_PIN:-} ]] || compose+=(-f "$CI_COMPOSE_PIN")

# Every application shard needs a machine: the matrix in the workflow must name as many application passes as
# ZAP_APPLICATION_SHARDS makes documents, or a shard would be split off and scanned by nobody.
shards=${ZAP_APPLICATION_SHARDS:-1}
named=$(grep -oE '^ +- application-[0-9]+$' "$root/.github/workflows/pull-request.yml" | sort -u | wc -l)
if [[ $named != "$shards" ]]; then
  echo "ZAP_APPLICATION_SHARDS is $shards but pull-request.yml names $named application passes" >&2
  exit 1
fi
export ZAP_APPLICATION_SHARDS=$shards

"${compose[@]}" up -d --no-build postgres resp jube-r jube jube-monitoring jube-otel-listener fluxnova
"$root/.github/zap/wait-healthy.sh"
"$root/.github/zap/authenticate.sh"
python3 "$root/.github/zap/scan-credentials.py" provision
curl -sS -f -b cookies.txt -o swagger.json "$BaseUrl/swagger/v1/swagger.json"
python3 "$root/.github/zap/split-openapi.py"
