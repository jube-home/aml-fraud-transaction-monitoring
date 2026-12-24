#!/usr/bin/env bash
# Run the pull request gate's jobs on this machine through the same scripts the workflow calls, so a change to the
# pipeline or to the code is known to pass before it reaches a pull request.
#
#   ci/local.sh lint                 actionlint and zizmor over the workflows, syntax of every CI script
#   ci/local.sh develop              the Develop workflow on a clean clone of HEAD with CI=true: lint, a Release build, ci/units.sh against a Redis
#                                    on port 6379 (the image is read from develop.yml)
#   ci/local.sh vue                  the Vue job (vue.yml's steps) on a clean clone of HEAD
#   ci/local.sh helm                 the Helm job (helm.yml's commands); needs helm installed
#   ci/local.sh ready develop|master what to run before a push: develop is the Develop workflow, master is every job of the gate
#                                    (develop, all, the Vue and Helm jobs) and then the verdict; it fails when helm or codeql is
#                                    missing unless LOCAL_CI_ALLOW_MISSING names it, and ends by listing what no run here covers
#   ci/local.sh verdict              run nothing: say whether every job of the gate has passed here on the files of HEAD, from
#                                    the records the commands below leave in .ci/ready, and fail when one has not
#   ci/local.sh build                ci/build.sh with the workflow's filters, planned for this machine
#   ci/local.sh tests [suite] [n]    run a suite's planned shards, n side by side (default: units-and-services, 3)
#   ci/local.sh images               ci/images.sh
#   ci/local.sh zap [pass...]        stand up the ZAP stack, run the passes (default: the workflow's matrix), gate
#                                    them, write .ci/zap/evidence.md, tear it down
#   ci/local.sh soak [knee]          the soak, or with knee the calibration of its rate (see ci/soak.sh), stack 41
#   ci/local.sh journeys [args]      the Playwright stack suite against a running stack (see ci/journeys.sh), stack 42, on as
#                                    many processors as the workflow's runner for the job has; arguments go to Playwright
#   ci/local.sh codeql               the CodeQL analysis and its gate, over the committed files as CI checks them out; as in
#                                    the workflow the gate only reports unless CODEQL_GATE=enforce
#   ci/local.sh all                  lint, build, the journeys, the images, both suites, the soak, every ZAP pass, CodeQL: the
#                                    order of the workflow's ladder, so the first failure stops what would have followed
#
# The filters and shard counts are read out of .github/workflows/pull-request.yml, so they cannot drift from CI.
# The dev stack must be down for zap: the compose services keep their fixed container names.
#
# Every command runs as a runner does: CI=true, which turns on the corpus, schema and hierarchy checks of the build and
# gives Playwright its retries, one worker and a headless browser, and ZAP_FRESH_STACK=1, which gives each ZAP pass a stack
# of its own. Set either to something else to run differently.
#
# CI_CPUSET (a processor list as taskset takes it, for example 0-3) pins a command, its stacks and its browser to those
# processors. The journeys are pinned without it to the first processors of this machine, as many as the runner the
# workflow names for the job has (4); CI_CPUSET=all leaves them unpinned, and the verdict does not accept such a run.
#
# A command that passes, run whole and with CI=true, leaves a record in .ci/ready: the commit, the tree of files it ran
# on and whether the working tree was clean. The verdict accepts a record only for the tree of HEAD and a clean working
# tree, so a change to any file after a job ran means the job is run again, and a change to the commit message alone does not.

set -euo pipefail

export CI=${CI:-true}
export ZAP_FRESH_STACK=${ZAP_FRESH_STACK:-1}

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
workflow=$root/.github/workflows/pull-request.yml
ready=$root/.ci/ready
self=$root/ci/local.sh
cd "$root"

runner_processors() {
  local count
  count=$(awk -v job="  $1:" '$0 == job { in_job = 1; next } in_job && /^  [a-z-]+:$/ { exit } in_job && /runs-on:/ { if (match($0, /[0-9]+vcpu/)) print substr($0, RSTART, RLENGTH - 4); exit }' "$workflow")
  [[ -n $count ]] || { echo "could not read the runner of the $1 job from the workflow" >&2; exit 1; }
  echo $(( count < $(nproc --all) ? count : $(nproc --all) ))
}

if [[ ${1:-} == journeys && -z ${CI_CPUSET:-} ]]; then
  CI_CPUSET=0-$(( $(runner_processors journeys) - 1 ))
fi
[[ ${CI_CPUSET:-} != all ]] || unset CI_CPUSET
if [[ -n ${CI_CPUSET:-} && -z ${LOCAL_CI_PINNED:-} ]]; then
  export CI_CPUSET LOCAL_CI_PINNED=1
  exec taskset -c "$CI_CPUSET" "$self" "$@"
fi

tree_state() {
  [[ -z $(git status --porcelain) ]] && echo clean || echo dirty
}

began_commit=$(git rev-parse HEAD)
began_state=$(tree_state)
unchecked=

record() {
  local name=$1
  mkdir -p "$ready"
  rm -f "$ready/$name"
  if [[ -n $unchecked ]]; then
    echo "not recorded: $name was not checked on this machine"
  elif [[ $(git rev-parse HEAD) != "$began_commit" || $(tree_state) != "$began_state" ]]; then
    echo "not recorded: the commit or the working tree changed while $name ran"
  else
    printf '%s %s CI=%s cpus=%s commit=%s at=%s%s\n' "$(git rev-parse 'HEAD^{tree}')" "$began_state" "$CI" "${CI_CPUSET:-all}" \
      "$began_commit" "$(date -u +%FT%TZ)" "${2:+ $2}" > "$ready/$name"
  fi
}

verdict() {
  local tree commit names name line bad=0
  tree=$(git rev-parse 'HEAD^{tree}')
  commit=$(git rev-parse HEAD)
  names=$(python3 ci/wiring.py "$workflow" local | sed 's/^tests$/tests-units-and-services\ntests-pen-test/')
  echo
  echo "The gate's jobs on this machine, for commit $commit:"
  if [[ $(tree_state) != clean ]]; then
    echo "  NOT SAFE  the working tree has changes that are not committed, so no run here was of the commit"
    bad=1
  fi
  for name in lint $names; do
    line=$(cat "$ready/$name" 2>/dev/null || true)
    if [[ -z $line ]]; then
      echo "  NOT RUN   $name"
      bad=1
    elif [[ $line != "$tree clean CI=true "* ]]; then
      echo "  STALE     $name ran on other files, on a working tree with changes, or without CI=true: $line"
      bad=1
    elif [[ $name == journeys && $line == *" cpus=all "* ]]; then
      echo "  UNPINNED  journeys ran on every processor of this machine, which the runner does not have: $line"
      bad=1
    else
      echo "  passed    $name (${line#* clean })"
    fi
  done
  not_covered
  if (( bad )); then
    echo
    echo "NOT SAFE TO PUSH: run what is listed above as not run, stale or unpinned, on this commit."
    return 1
  fi
  echo
  echo "Every job of the gate that can run here passed on the files of $commit. What is listed as not covered is still not proven."
}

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
  python3 -c 'import yaml' 2>/dev/null || { echo "PyYAML is not installed (pip install pyyaml); ci/wiring.py needs it to read the workflow" >&2; return 1; }
  python3 ci/wiring.py "$workflow"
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
    unchecked=1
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
  * the hardware: GitHub's runners are a different machine, with different load, cores and timing; only the journeys are
    pinned to the runner's number of processors here
  * the repository's secrets and variables, which this machine cannot see: CI_RUNNER_* overrides, SOAK_GATE, SOAK_RATE, ZAP_GATE,
    CODEQL_GATE, CODEQL_FAIL_LEVEL, the embedding key
  * what GitHub holds: the code scanning alerts and their dismissals, the ruleset of master and its own checks
  * the changes job and the gate job of the workflow, and the order GitHub starts the jobs in (ci/wiring.py reads the
    order from the file, it does not run it)
  * the journeys' example chats against the inference backend, unless ASKJOOBY_API_KEY was set for the run
  * the network: image pulls from Docker Hub and Quay, package restores and the scanners' databases, from GitHub's network
  * anything listed above as NOT CHECKED
TEXT
}

codeql_scan() {
  local tool=${CODEQL:-$(command -v codeql || true)}
  if [[ -z $tool ]]; then
    unchecked=1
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
  if [[ ${CODEQL_GATE:-report} == enforce ]]; then
    python3 .github/codeql/gate.py .github/codeql/accepted.json .ci/codeql || status=1
    echo "CODEQL_GATE=enforce: on GitHub the job fails on the alerts GitHub holds open, and accepted.json is not read there."
    echo "Dismiss each of these in GitHub, as a false positive with its reason, before the push:"
    python3 -c 'import json, sys; [print(f"  * {e[\"rule\"]} in {e[\"path\"]}") for e in json.load(open(sys.argv[1]))]' .github/codeql/accepted.json
  else
    python3 .github/codeql/gate.py .github/codeql/accepted.json .ci/codeql \
      || echo "CODEQL_GATE is report, as the workflow's default: the findings above are listed and do not fail the job"
  fi
  return $status
}

case "${1:-}" in
  lint) lint; record lint ;;
  develop) develop; record develop ;;
  vue) vue; record vue ;;
  helm) helm_job; record helm ;;
  verdict) verdict ;;
  ready)
    case "${2:-}" in
      develop)
        "$self" develop
        "$self" vue
        "$self" helm
        not_covered
        ;;
      master)
        "$self" develop
        "$self" all
        "$self" vue
        "$self" helm
        verdict
        ;;
      *) echo "usage: ci/local.sh ready develop|master" >&2; exit 2 ;;
    esac
    ;;
  codeql) codeql_scan; record codeql "gate=${CODEQL_GATE:-report}" ;;
  build) UNITS_SHARDS=${UNITS_SHARDS:-6} PENTEST_SHARDS=${PENTEST_SHARDS:-2} ci/build.sh; record build ;;
  tests)
    shift
    tests "$@"
    record "tests-${1:-units-and-services}"
    ;;
  images) ci/images.sh; record images ;;
  soak)
    shift
    ci/soak.sh "$@"
    (( $# )) || record soak
    ;;
  journeys)
    shift
    ci/journeys.sh "$@"
    (( $# )) || record journeys "${ASKJOOBY_API_KEY:+live-chats=run}"
    ;;
  zap)
    shift
    zap "$@"
    (( $# )) || record zap
    ;;
  all)
    "$self" lint
    "$self" build
    "$self" journeys
    "$self" images
    "$self" tests units-and-services 3
    "$self" tests pen-test 2
    "$self" soak
    "$self" zap
    "$self" codeql
    ;;
  *) sed -n '2,26p' "$0"; exit 2 ;;
esac
