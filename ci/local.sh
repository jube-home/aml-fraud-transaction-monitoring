#!/usr/bin/env bash
# Run the pull request gate's jobs on this machine through the same scripts the workflow calls, so a change to the
# pipeline or to the code is known to pass before it reaches a pull request.
#
#   ci/local.sh lint                 actionlint and zizmor over the workflows, syntax of every CI script
#   ci/local.sh develop              the Develop workflow on a clean clone of HEAD with CI=true: lint, a Release build, ci/units.sh against a Redis
#                                    on port 6379 (the image is read from develop.yml)
#   ci/local.sh vue                  the Vue job (vue.yml's steps) on a clean clone of HEAD
#   ci/local.sh helm                 the Helm job (helm.yml's commands); needs helm installed
#   ci/local.sh ready develop|master what to run before a push: develop is the Develop workflow, master is all, the Vue and Helm jobs
#                                    and CodeQL; it fails when helm or codeql is missing unless LOCAL_CI_ALLOW_MISSING names it, and ends by
#                                    listing what no run on this machine covers
#   ci/local.sh build                ci/build.sh with the workflow's filters, planned for this machine
#   ci/local.sh tests [suite] [n]    run a suite's planned shards, n side by side (default: units-and-services, 3)
#   ci/local.sh images               ci/images.sh
#   ci/local.sh zap [pass...]        stand up the ZAP stack, run the passes (default: the workflow's matrix), gate
#                                    them, write .ci/zap/evidence.md, tear it down
#   ci/local.sh soak [knee]          the soak, or with knee the calibration of its rate (see ci/soak.sh), stack 41
#   ci/local.sh journeys             the Playwright stack suite against a running stack (see ci/journeys.sh), stack 42
#   ci/local.sh codeql               the CodeQL analysis and its gate, over the committed files as CI checks them out
#   ci/local.sh all                  lint, build, both suites, soak, journeys, images, every ZAP pass, CodeQL
#
# The filters and shard counts are read out of .github/workflows/pull-request.yml, so they cannot drift from CI.
# The dev stack must be down for zap: the compose services keep their fixed container names.
#
# Every command runs as a runner does: CI=true, which turns on the corpus, schema and hierarchy checks of the build and
# gives Playwright its retries, one worker and a headless browser, and ZAP_FRESH_STACK=1, which gives each ZAP pass a stack
# of its own. Set either to something else to run differently.

set -euo pipefail

export CI=${CI:-true}
export ZAP_FRESH_STACK=${ZAP_FRESH_STACK:-1}

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
workflow=$root/.github/workflows/pull-request.yml
cd "$root"

workflow_env() {
  awk -v key="$1:" '$1 == key { sub(/^[^:]*: */, ""); gsub(/^"|"$/, ""); print; exit }' "$workflow"
}

export UNITS_FILTER=${UNITS_FILTER:-$(workflow_env UNITS_FILTER)}
export PENTEST_FILTER=${PENTEST_FILTER:-$(workflow_env PENTEST_FILTER)}

lint() {
  docker run --rm -v "$root":/repo:ro --workdir /repo rhysd/actionlint:1.7.7 -color
  if command -v zizmor >/dev/null; then
    zizmor --min-severity medium .github/workflows
  else
    echo "zizmor is not installed (pipx install zizmor); skipping the workflow security lint"
  fi
  for script in ci/*.sh .github/zap/*.sh; do bash -n "$script"; done
  for script in ci/*.py .github/zap/*.py; do python3 -m py_compile "$script"; done
  echo "lint clean"
}

tests() {
  local suite=${1:-units-and-services} side_by_side=${2:-3} total first failed=0
  total=$(ls .ci/shards/"$suite"-*.filter 2>/dev/null | wc -l)
  (( total > 0 )) || { echo "no plan for $suite: run ci/local.sh build first" >&2; exit 1; }
  rm -rf .ci/results/"$suite"-*
  for (( first = 1; first <= total; first += side_by_side )); do
    ci/runner.sh "$suite" "$first" $(( total - first + 1 < side_by_side ? total - first + 1 : side_by_side )) || failed=1
  done
  python3 ci/shards.py timings .ci/timings.json "$suite" .ci/results/"$suite"-*/first-run.trx
  return "$failed"
}

vue() {
  local dir sha status=0 line
  if ss -ltn | grep -q ":4173 "; then echo "port 4173 is in use; the Playwright tests serve the build there" >&2; exit 1; fi
  lint
  dir=$(mktemp -d "${TMPDIR:-/tmp}/jube-vue.XXXXXX")
  sha=$(git rev-parse HEAD)
  git clone -q --no-checkout "$root" "$dir"
  git -C "$dir" checkout -q "$sha"
  (
    cd "$dir/Jube.App/Vue"
    while IFS= read -r line; do
      line=${line//--with-deps /}
      echo "+ $line"
      bash -c "$line" || exit 1
    done < <(sed -n 's/^      - run: \(.*\)$/\1/p' "$root/.github/workflows/vue.yml")
  ) || status=1
  rm -rf "$dir"
  return "$status"
}

helm_job() {
  local line
  if ! command -v helm >/dev/null; then
    missing_tool helm "https://helm.sh/docs/intro/install"
    return
  fi
  while IFS= read -r line; do
    echo "+ $line"
    bash -c "$line" || return 1
  done < <(sed -n 's/^        run: \(helm .*\)$/\1/p' .github/workflows/helm.yml)
}

develop() {
  local name=jube-ci-develop-resp status=0 image dir sha
  image=$(awk '/^  units:/ { in_job = 1 } in_job && /image:/ { print $2; exit }' .github/workflows/develop.yml)
  [[ -n $image ]] || { echo "could not read the Redis image from develop.yml" >&2; exit 1; }
  if ss -ltn | grep -q ':6379 '; then echo "port 6379 is in use; the tests connect to localhost:6379" >&2; exit 1; fi
  lint
  git diff --quiet HEAD -- || echo "uncommitted changes are not tested: the job runs the commit, as CI checks it out"
  dir=$(mktemp -d "${TMPDIR:-/tmp}/jube-develop.XXXXXX")
  sha=$(git rev-parse HEAD)
  git clone -q --no-checkout "$root" "$dir"
  git -C "$dir" checkout -q "$sha"
  docker rm -f "$name" >/dev/null 2>&1 || true
  docker run -d --name "$name" -p 6379:6379 "$image" >/dev/null
  until docker exec "$name" redis-cli ping >/dev/null 2>&1; do sleep 1; done
  (
    cd "$dir"
    dotnet restore && dotnet build --no-restore -c Release -p:SkipClientBuild=true || exit 1
    env -u JubeTestConnectionString -u JubeTestRespConnectionString -u ConnectionString ci/units.sh "$root/.ci/develop-results"
  ) || status=1
  docker rm -f "$name" >/dev/null 2>&1 || true
  rm -rf "$dir"
  return "$status"
}

zap() {
  local passes=("$@") status=0
  export ZAP_APPLICATION_SHARDS=${ZAP_APPLICATION_SHARDS:-$(workflow_env ZAP_APPLICATION_SHARDS)}
  (( ${#passes[@]} )) || mapfile -t passes < <(grep -oE '^ +- [a-z]+(-[a-z0-9]+)?$' "$workflow" | awk '{ print $2 }' | grep -E '^(invoke|application-[0-9]+|administration|authentication-(key|session)|ui|access)$')
  if docker ps -a --format '{{.Names}}' | grep -qxE 'jube|postgres|resp'; then
    echo "a container named jube, postgres or resp exists; bring the dev stack down first" >&2
    exit 1
  fi
  local secrets
  secrets=$(mktemp -d)
  export COMPOSE_PROJECT_NAME=jube-zap BaseUrl=http://localhost:5001 DockerComposeEnableUploadScan=False
  for name in PostgresPassword JWTKey ApiHmacKey PasswordHashingKey ElementSymmetricEncryptionKey CaseSimilarityHashingKey; do
    export "DockerCompose$name=$(head -c 48 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | head -c 48)"
  done
  # In CI every pass has a machine and a stack of its own; here they share one stack and run one after another,
  # so a pass meets whatever the pass before it did to the data. ZAP_FRESH_STACK=1 rebuilds the stack per pass.
  (
    cd "$secrets"
    compose=(docker compose -f "$root/docker-compose.yml" -f "$root/.github/zap/docker-compose.zap.yml")
    trap '"${compose[@]}" down -v >/dev/null 2>&1; rm -rf "$secrets"' EXIT
    rm -rf "$root/.ci/zap"
    "$root/.github/zap/prepare.sh"
    first=1
    for pass in "${passes[@]}"; do
      if [[ -n ${ZAP_FRESH_STACK:-} && -z $first ]]; then
        "${compose[@]}" down -v >/dev/null 2>&1
        "$root/.github/zap/prepare.sh"
      fi
      first=
      "$root/.github/zap/scan.sh" "$pass" || status=1
    done
    python3 "$root/.github/zap/gate.py" "$root/.github/zap/accepted.json" "$root"/.ci/zap/report-*.json || status=1
    python3 "$root/.github/zap/insight.py" "$root/.ci/zap" > "$root/.ci/zap/evidence.md"
    echo "what was tested and what was found: $root/.ci/zap/evidence.md"
    exit $status
  )
}

missing_tool() {
  local name=$1 hint=$2
  if [[ ",${LOCAL_CI_ALLOW_MISSING:-}," == *",$name,"* ]]; then
    echo "NOT CHECKED: $name is not installed ($hint); accepted by LOCAL_CI_ALLOW_MISSING"
    return 0
  fi
  echo "$name is not installed ($hint), so its job cannot be checked here. Install it, or set LOCAL_CI_ALLOW_MISSING=$name to run without it and have it reported as not checked" >&2
  return 1
}

not_covered() {
  cat <<'TEXT'

Not covered by a run on this machine, whatever it printed:
  * the hardware: GitHub's runners are a different machine, with different load, cores and timing
  * the repository's secrets and variables, which this machine cannot see: CI_RUNNER_* overrides, SOAK_GATE, SOAK_RATE, ZAP_GATE, the embedding key
  * the network: image pulls from Docker Hub and Quay, package restores and the scanners' databases, from GitHub's network
  * anything listed above as NOT CHECKED
TEXT
}

codeql_scan() {
  local tool=${CODEQL:-$(command -v codeql || true)}
  if [[ -z $tool ]]; then
    missing_tool codeql "set CODEQL or put it on PATH"
    return
  fi
  local work status=0
  mkdir -p "$root/.ci"
  work=$(mktemp -d -p "$root/.ci")
  rm -rf "$root/.ci/codeql"
  mkdir -p "$work/source" "$root/.ci/codeql"
  git archive HEAD -- . ':(exclude)Jube.App/Rag/Corpus' | tar -x -C "$work/source"
  local built="dotnet build Jube.sln -c Debug -p:SkipClientBuild=true -p:RagCorpus=false -p:SchemaConstitute=false -p:UseSharedCompilation=false -nodeReuse:false"
  for language in csharp javascript; do
    local mode=(--build-mode=none)
    [[ $language == csharp ]] && mode=(--command="$built")
    "$tool" database create "$work/$language" --language="$language" "${mode[@]}" \
      --source-root="$work/source" --threads=0 || status=1
    "$tool" database analyze "$work/$language" \
      "codeql/$language-queries:codeql-suites/$language-security-and-quality.qls" \
      --format=sarif-latest --output="$root/.ci/codeql/$language.sarif" --threads=0 || status=1
  done
  rm -rf "$work"
  python3 - <<'PY' || status=1
import glob, json, re
config = open(".github/codeql/codeql-config.yml").read()
excluded = set(re.findall(r"^\s+id:\s*(\S+)", config, re.M))
patterns = re.findall(r"^\s+-\s+'([^']+)'\s*$", config, re.M)
ignore = [re.compile("^" + re.escape(p).replace(r"\*\*/", "(?:.*/)?").replace(r"/\*\*", "(?:/.*)?").replace(r"\*", "[^/]*") + "$") for p in patterns]
def ignored(result):
    uri = result["locations"][0]["physicalLocation"]["artifactLocation"]["uri"]
    return any(p.match(uri) for p in ignore)
for path in glob.glob(".ci/codeql/*.sarif"):
    sarif = json.load(open(path))
    for run in sarif["runs"]:
        run["results"] = [r for r in run.get("results", []) if r.get("ruleId") not in excluded and not ignored(r)]
        print(f"{path}: {len(run['results'])} results after the config's exclusions (the upload limit is 25000)")
    json.dump(sarif, open(path, "w"))
PY
  python3 .github/codeql/gate.py .github/codeql/accepted.json .ci/codeql || status=1
  return $status
}

case "${1:-}" in
  lint) lint ;;
  develop) develop ;;
  vue) vue ;;
  helm) helm_job ;;
  ready)
    case "${2:-}" in
      develop) develop && vue && helm_job && not_covered ;;
      master) "$0" all && vue && helm_job && codeql_scan && not_covered ;;
      *) echo "usage: ci/local.sh ready develop|master" >&2; exit 2 ;;
    esac
    ;;
  codeql) codeql_scan ;;
  build) UNITS_SHARDS=${UNITS_SHARDS:-6} PENTEST_SHARDS=${PENTEST_SHARDS:-2} ci/build.sh ;;
  tests) shift; tests "$@" ;;
  images) ci/images.sh ;;
  soak) shift; ci/soak.sh "$@" ;;
  journeys) ci/journeys.sh ;;
  zap) shift; zap "$@" ;;
  all)
    lint
    UNITS_SHARDS=${UNITS_SHARDS:-6} PENTEST_SHARDS=${PENTEST_SHARDS:-2} ci/build.sh
    tests units-and-services 3
    tests pen-test 2
    ci/soak.sh
    ci/journeys.sh
    ci/images.sh
    zap
    codeql_scan
    ;;
  *) sed -n '2,21p' "$0"; exit 2 ;;
esac
