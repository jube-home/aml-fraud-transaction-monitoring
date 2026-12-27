#!/usr/bin/env bash
# Run the pull request gate's jobs on this machine through the same scripts the workflow calls, so a change to the
# pipeline or to the code is known to pass before it reaches a pull request.
#
#   ci/local.sh lint                 actionlint and zizmor over the workflows, syntax of every CI script
#   ci/local.sh develop              the gate's units job on a clean clone of HEAD with CI=true: lint, a Release build, ci/units.sh against a Redis
#                                    on port 6379 (the image is read from pull-request.yml)
#   ci/local.sh vue                  the Vue job (vue.yml's steps) on a clean clone of HEAD
#   ci/local.sh helm                 the Helm job (helm.yml's commands); needs helm installed
#   ci/local.sh ready master         what to run before a push: every job of the gate
#                                    (develop, all, the Vue and Helm jobs) and then the verdict; it fails when helm or codeql is
#                                    missing unless LOCAL_CI_ALLOW_MISSING names it, and ends by listing what no run here covers
#   ci/local.sh verdict              run nothing: say whether every job of the gate has passed here on the files of HEAD, from
#                                    the records the commands below leave in .ci/ready, and fail when one has not
#   ci/local.sh build                ci/build.sh with the workflow's filters, planned for this machine
#   ci/local.sh tests [suite] [n]    run a suite's planned shards, n side by side (default: units-and-services, the workflow's stacks)
#   ci/local.sh images               ci/images.sh
#   ci/local.sh zap [pass...]        stand up the ZAP stack, run the passes (default: the workflow's matrix), gate
#                                    them, write .ci/zap/evidence.md, tear it down
#   ci/local.sh soak [knee]          the soak, or with knee the calibration of its rate (see ci/soak.sh), stack 41
#   ci/local.sh journeys [args]      the Playwright stack suite against a running stack (see ci/journeys.sh), stack 42, on as
#                                    many processors as the workflow's runner for the job has; arguments go to Playwright
#   ci/local.sh codeql               the CodeQL analysis and its gate, over the committed files as CI checks them out; as in
#                                    the workflow the gate only reports unless CODEQL_GATE=enforce
#   ci/local.sh pins                 run nothing: print each command's runner, the processors and memory it is pinned to here, its
#                                    timeout and the Node major the workflow sets up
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
# Every job command is pinned to the runner the workflow names for the job (ci/wiring.py pins reads the label, its vCPU
# and its memory, 4 GB a vCPU, and the job's timeout-minutes): the command re-runs itself under taskset on that many
# processors, the slowest cores of this machine first (LOCAL_CI_CPU_ORDER overrides the order), inside a systemd user
# scope with MemoryMax of the runner's memory and no swap. Every container the job starts is given the same processors
# and memory, TZ is UTC and LANG and LC_ALL are C.UTF-8, and the Node major must be the one the job's workflow sets up
# (LOCAL_CI_ALLOW_MISSING=node runs without it and reports the job as not checked). A repository variable that
# changes a runner is passed as the variable of the same name, for example CI_RUNNER_MEDIUM=sengi-basic-8-ubuntu-2404.
# CI_CPUSET given by hand (a processor list as taskset takes it, for example 0-3) replaces the derived processors and is
# recorded as pin=manual; CI_CPUSET=all leaves the job unpinned, and the verdict does not accept such a run. The ready
# and all commands start each job themselves and drop CI_CPUSET, so a hand pin applies to a single job command only. A
# LOCAL_CI_CPU_ORDER is recorded as pin=derived-reordered. A command is stopped at its workflow's timeout-minutes times the legs the workflow runs as separate jobs (ZAP passes, machines of a suite, CodeQL languages), and the
# elapsed time is the longest single leg of the command (a ZAP pass, a machine's batch of a suite, a CodeQL language),
# because the workflow runs those as separate jobs. A record is refused when the job's container watcher ended early.
# A job whose Node major is not on PATH gets it from ci/node.sh; if that fails it is reported as not checked, with the reason, and its record is not written, so the
# verdict stays NOT SAFE until a machine with that Node major runs it.
#
# A command that passes, run whole and with CI=true, leaves a record in .ci/ready: the commit, the tree of files it ran
# on, whether the working tree was clean, and what the job ran on: runner, vCPU, processors, memory limit, the highest
# memory the job and its containers used, the minutes it took against its timeout, the time zone, Node and .NET. A record
# is refused, and the job fails, when a container of the job started without the job's processors and memory, when the
# peak passed 85% of the runner's memory, or when the longest leg plus the runner's overhead for checkout, setup and artifact transfer passed 85% of its timeout (more than 60% is a warning, and a leg of more than 100 minutes warns that it is close to the 2 hour limit Sengi applies on the free tier).
# The verdict accepts a record only for the tree of HEAD, a clean working tree and a pin that is no wider than the
# runner's now, so a change to any file after a job ran means the job is run again, and a change to the commit message
# alone does not.

set -euo pipefail

export CI=${CI:-true}
export ZAP_FRESH_STACK=${ZAP_FRESH_STACK:-1}

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
workflow=$root/.github/workflows/pull-request.yml
ready=$root/.ci/ready
self=$root/ci/local.sh
cd "$root"

command_name=${1:-}
job_command=
case $command_name in
  lint|build|develop|tests|soak|journeys|images|zap|codeql|vue|helm) job_command=1 ;;
esac

run_job() {
  env -u CI_CPUSET -u CI_MEMORY -u LOCAL_CI_PINNED -u CI_PIN "$self" "$@"
}

if [[ -n $job_command && -z ${LOCAL_CI_PINNED:-} && -z ${GITHUB_ACTIONS:-} ]]; then
  pin=derived${LOCAL_CI_CPU_ORDER:+-reordered}
  if [[ ${CI_CPUSET:-} == all ]]; then
    export LOCAL_CI_PINNED=1 CI_PIN=unpinned
    unset CI_CPUSET
  else
    read -r _ job label vcpu memory timeout node legs overhead < <(python3 ci/wiring.py pins | awk -v c="$command_name" '$1 == c') || true
    [[ -n ${vcpu:-} ]] || { echo "could not read the runner of the $command_name job from the workflows" >&2; exit 1; }
    short=
    have=$(nproc --all)
    if [[ -n ${CI_CPUSET:-} ]]; then
      pin=manual
    else
      (( have >= vcpu )) || short=$have/$vcpu
      CI_CPUSET=$(python3 ci/wiring.py cpus $(( have < vcpu ? have : vcpu )))
    fi
    command -v systemd-run >/dev/null || { echo "systemd-run is needed to give the job the runner's memory (MemoryMax) and is not installed" >&2; exit 1; }
    export CI_CPUSET CI_MEMORY="${memory}G" CI_RUNNER_LABEL=$label CI_RUNNER_VCPU=$vcpu CI_PIN=$pin CI_TIMEOUT=$timeout CI_LEGS=$legs CI_OVERHEAD=$overhead CI_NODE=$node CI_SHORT=$short CI_JOB=$command_name LOCAL_CI_PINNED=1
    inhibit=()
    command -v systemd-inhibit >/dev/null && inhibit=(systemd-inhibit --what=sleep:idle --who=jube-ci "--why=local CI $command_name" --mode=block)
    exec ${inhibit[@]+"${inhibit[@]}"} systemd-run --user --scope --quiet --collect -p MemoryMax="${memory}G" -p MemorySwapMax=0 taskset -c "$CI_CPUSET" timeout --foreground "$(( timeout * legs ))m" "$self" "$@"
  fi
fi

cpus=()
if [[ -n ${CI_CPUSET:-} ]]; then
  cpus=(--cpuset-cpus "$CI_CPUSET" --label "jube.ci.job=${CI_JOB:-}")
  [[ -z ${CI_MEMORY:-} ]] || cpus+=(--memory "$CI_MEMORY" --memory-swap "$CI_MEMORY")
fi

tree_state() {
  [[ -z $(git status --porcelain) ]] && echo clean || echo dirty
}

began_commit=$(git rev-parse HEAD)
began_state=$(tree_state)
unchecked=
settings_differ=
cleanup_dirs=()
legs=$root/.ci/pin/$command_name.legs

mark_leg() {
  mkdir -p "$root/.ci/pin"
  echo $(( SECONDS - $1 )) >> "$legs"
}

leg() {
  local started=$SECONDS rc=0
  "$@" || rc=$?
  mark_leg "$started"
  return "$rc"
}

longest_seconds() {
  local longest=0 value
  if [[ -s $legs ]]; then
    while read -r value; do
      (( value <= longest )) || longest=$value
    done < "$legs"
    echo "$longest"
  else
    echo "$SECONDS"
  fi
}

watcher=
watch_failed=
stop_watch() {
  if [[ -n $watcher ]]; then
    kill -0 "$watcher" 2>/dev/null || watch_failed=1
    kill "$watcher" 2>/dev/null
    wait "$watcher" 2>/dev/null || true
  fi
  watcher=
}

pin_refusal() {
  local peak_mb limit_mb bad took leg_minutes reason
  [[ -n ${CI_RUNNER_VCPU:-} ]] || return 0
  if [[ -n $watch_failed ]]; then
    echo "not recorded: the watcher of $command_name's containers ended before the job did, so nothing proves the containers were pinned"
    return 1
  fi
  bad=$(grep -cE 'NOT-PINNED|WATCH-FAILED' "$root/.ci/pin/$command_name.containers" 2>/dev/null || true)
  if (( ${bad:-0} > 0 )); then
    echo "not recorded: $bad container(s) of $command_name started without the job's processors and memory, or could not be watched (.ci/pin/$command_name.containers)"
    return 1
  fi
  took=$(longest_seconds)
  peak_mb=$(cat "$root/.ci/pin/$command_name.peak" 2>/dev/null || echo 0)
  limit_mb=$(( ${CI_MEMORY%G} * 1024 ))
  if (( peak_mb * 100 > limit_mb * 85 )); then
    echo "not recorded: $command_name used ${peak_mb} MB at its peak, more than 85% of the runner's ${limit_mb} MB"
    return 1
  fi
  leg_minutes=$(( (took + 59) / 60 ))
  echo "$command_name: longest leg $leg_minutes minutes of ${CI_TIMEOUT}, plus ${CI_OVERHEAD:-0} for the runner's checkout, setup and artifact transfer; legs (seconds): $( [[ -s $legs ]] && tr '\n' ' ' < "$legs" || echo "$took")"
  if reason=$(python3 ci/wiring.py refusal "$leg_minutes" "${CI_OVERHEAD:-0}" "$CI_TIMEOUT"); then
    :
  else
    echo "not recorded: $reason"
    return 1
  fi
  (( took * 100 <= CI_TIMEOUT * 60 * 60 )) || echo "warning: the longest leg of $command_name took $leg_minutes of the workflow's $CI_TIMEOUT minutes; the runner's clock also covers checkout, setup and artifact transfer"
  python3 ci/wiring.py freetier "$leg_minutes"
  return 0
}

record() {
  local name=$1 fields=
  mkdir -p "$ready"
  rm -f "${ready:?}/${name:?}"
  stop_watch
  if [[ -n $unchecked ]]; then
    echo "not recorded: $name was not checked on this machine ($unchecked), so the verdict lists it as NOT RUN"
  elif [[ -n $settings_differ ]]; then
    echo "not recorded: $name ran with settings that differ from the workflow's:$settings_differ"
  elif [[ $(git rev-parse HEAD) != "$began_commit" || $(tree_state) != "$began_state" ]]; then
    echo "not recorded: the commit or the working tree changed while $name ran"
  elif ! pin_refusal; then
    :
  else
    if [[ -n ${CI_RUNNER_VCPU:-} ]]; then
      fields=" runner=$CI_RUNNER_LABEL vcpu=$CI_RUNNER_VCPU mem=${CI_MEMORY} peak=$(( ($(cat "$root/.ci/pin/$command_name.peak" 2>/dev/null || echo 0) + 1023) / 1024 ))G elapsed=$(( $(longest_seconds) / 60 ))+${CI_OVERHEAD:-0}/${CI_TIMEOUT}m tz=${TZ:-} node=$(node --version 2>/dev/null || echo none) dotnet=$(dotnet --version 2>/dev/null || echo none) pin=${CI_PIN:-derived}"
      [[ -z ${CI_SHORT:-} ]] || fields+=" short=$CI_SHORT"
    fi
    printf '%s %s CI=%s cpus=%s commit=%s at=%s%s%s\n' "$(git rev-parse 'HEAD^{tree}')" "$began_state" "$CI" "${CI_CPUSET:-all}" \
      "$began_commit" "$(date -u +%FT%TZ)" "$fields" "${2:+ $2}" > "$ready/$name"
  fi
}

field() {
  sed -n "s/.* $2=\([^ ]*\).*/\1/p" <<< "$1"
}

verdict() {
  local tree commit names name line bad=0 pins_text command vcpu have_cpus have_mem short
  tree=$(git rev-parse 'HEAD^{tree}')
  commit=$(git rev-parse HEAD)
  pins_text=$(python3 ci/wiring.py pins)
  names=$(python3 ci/wiring.py "$workflow" local | sed 's/^tests$/tests-units-and-services\ntests-pen-test/') || { echo "NOT SAFE: ci/wiring.py reports problems; run ci/local.sh lint" >&2; return 1; }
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
    else
      command=${name%%-*}
      vcpu=$(awk -v c="$command" '$1 == c { print $4 }' <<< "$pins_text")
      have_cpus=$(field "$line" cpus)
      have_mem=$(field "$line" mem)
      short=$(field "$line" short)
      if [[ -z $have_cpus || $have_cpus == all ]]; then
        echo "  UNPINNED  $name ran on every processor of this machine, which the runner does not have: $line"
        bad=1
      elif (( $(python3 ci/wiring.py count "$have_cpus") > vcpu )); then
        echo "  UNPINNED  $name ran on more processors than the runner now has ($vcpu): $line"
        bad=1
      elif [[ -z $have_mem ]]; then
        echo "  UNPINNED  $name ran without the runner's memory limit: $line"
        bad=1
      else
        echo "  passed    $name (${line#* clean })${short:+ on fewer processors than the runner: $short}"
      fi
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

workflow_default() {
  sed -n "s/.*vars\.$1 || '\([^']*\)'.*/\1/p" "$workflow" | head -1
}

workflow_stacks() {
  case $1 in
    pen-test) workflow_env PENTEST_STACKS ;;
    *) workflow_env UNITS_STACKS ;;
  esac
}

export UNITS_FILTER=${UNITS_FILTER:-$(workflow_env UNITS_FILTER)}
export PENTEST_FILTER=${PENTEST_FILTER:-$(workflow_env PENTEST_FILTER)}

lint() {
  docker run --rm --user "$(id -u):$(id -g)" ${cpus[@]+"${cpus[@]}"} -v "$root":/repo:ro --workdir /repo rhysd/actionlint:1.7.7 -color .github/workflows/*.yml
  if command -v zizmor >/dev/null; then
    zizmor --min-severity medium .github/workflows
  else
    echo "zizmor is not installed (pipx install zizmor); skipping the workflow security lint"
  fi
  for script in ci/*.sh .github/zap/*.sh; do bash -n "$script"; done
  for script in ci/*.py .github/zap/*.py; do python3 -m py_compile "$script"; done
  python3 -m unittest discover -s ci -p 'test_*.py'
  python3 -c 'import yaml' 2>/dev/null || { echo "PyYAML is not installed (pip install pyyaml); ci/wiring.py needs it to read the workflow" >&2; return 1; }
  python3 ci/wiring.py "$workflow"
  echo "lint clean"
}

tests() {
  local suite=${1:-units-and-services} side_by_side total first failed=0
  side_by_side=${2:-$(workflow_stacks "$suite")}
  total=$(ls .ci/shards/"$suite"-*.filter 2>/dev/null | wc -l)
  (( total > 0 )) || { echo "no plan for $suite: run ci/local.sh build first" >&2; exit 1; }
  rm -rf .ci/results/"$suite"-*
  for (( first = 1; first <= total; first += side_by_side )); do
    leg ci/runner.sh "$suite" "$first" $(( total - first + 1 < side_by_side ? total - first + 1 : side_by_side )) || failed=1
  done
  python3 ci/shards.py timings .ci/timings.json "$suite" .ci/results/"$suite"-*/first-run.trx
  return "$failed"
}

vue() {
  local dir sha status=0 line
  if ss -ltn | grep -q ":4173 "; then echo "port 4173 is in use; the Playwright tests serve the build there" >&2; exit 1; fi
  lint
  mkdir -p "$root/.ci/work"
  dir=$(mktemp -d "$root/.ci/work/jube-vue.XXXXXX")
  cleanup_dirs+=("$dir")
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
    unchecked="helm is not installed"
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
  image=$(awk '/^  units:/ { in_job = 1 } in_job && /image:/ { print $2; exit }' .github/workflows/pull-request.yml)
  [[ -n $image ]] || { echo "could not read the Redis image from pull-request.yml" >&2; exit 1; }
  if ss -ltn | grep -q ':6379 '; then echo "port 6379 is in use; the tests connect to localhost:6379" >&2; exit 1; fi
  lint
  git diff --quiet HEAD -- || echo "uncommitted changes are not tested: the job runs the commit, as CI checks it out"
  mkdir -p "$root/.ci/work"
  dir=$(mktemp -d "$root/.ci/work/jube-develop.XXXXXX")
  cleanup_dirs+=("$dir")
  sha=$(git rev-parse HEAD)
  git clone -q --no-checkout "$root" "$dir"
  git -C "$dir" checkout -q "$sha"
  docker rm -f "$name" >/dev/null 2>&1 || true
  docker run -d ${cpus[@]+"${cpus[@]}"} --name "$name" -p 6379:6379 "$image" >/dev/null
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
  export ZAP_THREADS=${ZAP_THREADS:-$(workflow_env ZAP_THREADS)}
  export ZAP_RULE_MINUTES=${ZAP_RULE_MINUTES:-$(workflow_env ZAP_RULE_MINUTES)}
  export ZAP_SCAN_MINUTES=${ZAP_SCAN_MINUTES:-$(workflow_env ZAP_SCAN_MINUTES)}
  echo "ZAP settings as the workflow gives them: $ZAP_THREADS threads, rule ceiling ${ZAP_RULE_MINUTES}m, scan ceiling ${ZAP_SCAN_MINUTES}m"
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
    if [[ -n ${CI_CPUSET:-} ]]; then
      mkdir -p "$root/.ci/pin"
      export CI_COMPOSE_PIN=$root/.ci/pin/compose.yml
      {
        echo "services:"
        while read -r service state; do
          echo "  $service:"
          echo "    cpuset: \"$CI_CPUSET\""
          echo "    labels:"
          echo "      jube.ci.job: \"${CI_JOB:-}\""
          if [[ $state == open ]]; then
            echo "    mem_limit: ${CI_MEMORY:-0}"
            echo "    memswap_limit: ${CI_MEMORY:-0}"
          fi
        done < <("${compose[@]}" config --format json | python3 -c 'import json, sys; [print(n, "limited" if s.get("mem_limit") else "open") for n, s in json.load(sys.stdin)["services"].items()]')
      } > "$CI_COMPOSE_PIN"
      compose+=(-f "$CI_COMPOSE_PIN")
    fi
    trap '"${compose[@]}" down -v >/dev/null 2>&1; rm -rf "$secrets"' EXIT
    rm -rf "$root/.ci/zap"
    leg_start=$SECONDS
    "$root/.github/zap/prepare.sh"
    first=1
    for pass in "${passes[@]}"; do
      if [[ -n ${ZAP_FRESH_STACK:-} && -z $first ]]; then
        leg_start=$SECONDS
        "${compose[@]}" down -v >/dev/null 2>&1
        "$root/.github/zap/prepare.sh"
      fi
      first=
      "$root/.github/zap/scan.sh" "$pass" || status=1
      mark_leg "$leg_start"
      leg_start=$SECONDS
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
  * the hardware: GitHub's runners are a different machine; every job is pinned here to the runner's processors and memory,
    but the speed of a runner's processors and whether a vCPU is a thread or a core are not known, the Docker daemon and the
    kernel run on the other processors here and on the runner's own beside the job, Chromium still sees every processor,
    and the operating system is Fedora where the runner is Ubuntu
  * the repository's secrets and variables, which this machine cannot see: CI_RUNNER_* overrides, SOAK_GATE, SOAK_RATE, ZAP_GATE,
    the embedding key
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
    unchecked="codeql is not installed"
    missing_tool codeql "set CODEQL or put it on PATH"
    return
  fi
  local work status=0
  mkdir -p "$root/.ci" "$HOME/.cache/jube-ci"
  work=$(mktemp -d -p "$HOME/.cache/jube-ci")
  rm -rf "$root/.ci/codeql"
  mkdir -p "$work/source" "$root/.ci/codeql"
  git archive HEAD -- . ':(exclude)Jube.App/Rag/Corpus' | tar -x -C "$work/source"
  local built="dotnet build Jube.sln -c Debug -p:SkipClientBuild=true -p:RagCorpus=false -p:SchemaConstitute=false -p:UseSharedCompilation=false -nodeReuse:false"
  for language in csharp javascript; do
    local mode=(--build-mode=none) leg_start=$SECONDS
    [[ $language == csharp ]] && mode=(--command="$built")
    "$tool" database create "$work/$language" --language="$language" "${mode[@]}" \
      --source-root="$work/source" --threads=0 || status=1
    "$tool" database analyze "$work/$language" \
      "codeql/$language-queries:codeql-suites/$language-security-and-quality.qls" \
      --format=sarif-latest --output="$root/.ci/codeql/$language.sarif" --threads=0 || status=1
    mark_leg "$leg_start"
  done
  rm -rf "$work"
  python3 ci/codeql-filter.py .ci/codeql || status=1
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

prepare_job() {
  export TZ=UTC LANG=C.UTF-8 LC_ALL=C.UTF-8 MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0 UseSharedCompilation=false
  mkdir -p "$root/.ci/pin"
  rm -f "$legs"
  trap 'stop_watch; rm -rf ${cleanup_dirs[@]+"${cleanup_dirs[@]}"}' EXIT
  ci/describe.sh | tee "$root/.ci/pin/$command_name.describe"
  if [[ -n ${CI_NODE:-} && $CI_NODE != - ]]; then
    local have bin
    have=$(node --version 2>/dev/null | sed 's/^v\([0-9]*\).*/\1/' || true)
    if [[ $have != "$CI_NODE" ]] && bin=$(ci/node.sh "$CI_NODE" 2>/dev/null); then
      export PATH="$bin:$PATH"
      have=$(node --version 2>/dev/null | sed 's/^v\([0-9]*\).*/\1/' || true)
    fi
    if [[ $have != "$CI_NODE" ]]; then
      missing_tool node "the $command_name job sets up Node $CI_NODE and this machine has ${have:-none}" || exit 1
      unchecked="the $command_name job sets up Node $CI_NODE and this machine has ${have:-none}"
    fi
  fi
  if [[ -n ${CI_RUNNER_VCPU:-} && -n ${CI_CPUSET:-} ]]; then
    [[ $(nproc) -eq $(python3 ci/wiring.py count "$CI_CPUSET") ]] || { echo "the pin did not take: $(nproc) processors usable, $CI_CPUSET expected" >&2; exit 1; }
    [[ $(cat "/sys/fs/cgroup$(sed -n 's/^0:://p' /proc/self/cgroup)/memory.max") == $(( ${CI_MEMORY%G} * 1073741824 )) ]] || { echo "the memory limit did not take" >&2; exit 1; }
    echo "pinned: $command_name as $CI_RUNNER_LABEL (${CI_RUNNER_VCPU} vCPU, ${CI_MEMORY}), processors $CI_CPUSET, pin=${CI_PIN:-derived}${CI_SHORT:+, short $CI_SHORT}"
    ci/pin-watch.sh "$command_name" "$root/.ci/pin" "$CI_CPUSET" "${CI_MEMORY%G}" &
    watcher=$!
  fi
}
[[ -z $job_command ]] || prepare_job

case "${1:-}" in
  pins)
    while read -r command job label vcpu memory timeout node legs overhead; do
      printf '%-9s %-16s %-34s %2s vCPU %2s GB %3s min x %2s legs, %2s min overhead, node %-2s processors %s\n' "$command" "$job" "$label" "$vcpu" "$memory" "$timeout" "$legs" "$overhead" "$node" "$(python3 ci/wiring.py cpus "$(( vcpu < $(nproc --all) ? vcpu : $(nproc --all) ))")"
    done < <(python3 ci/wiring.py pins)
    ;;
  lint) lint; record lint ;;
  develop) develop; record develop ;;
  vue) vue; record vue ;;
  helm) helm_job; record helm ;;
  verdict) verdict ;;
  ready)
    case "${2:-}" in
      master)
        run_job develop
        run_job all
        run_job vue
        run_job helm
        verdict
        ;;
      *) echo "usage: ci/local.sh ready master" >&2; exit 2 ;;
    esac
    ;;
  codeql) codeql_scan; record codeql "gate=${CODEQL_GATE:-report}" ;;
  build) UNITS_SHARDS=${UNITS_SHARDS:-$(( $(workflow_env UNITS_MACHINES) * $(workflow_env UNITS_STACKS) ))} PENTEST_SHARDS=${PENTEST_SHARDS:-$(( $(workflow_env PENTEST_MACHINES) * $(workflow_env PENTEST_STACKS) ))} ci/build.sh; record build ;;
  tests)
    shift
    tests "$@"
    stacks=$(workflow_stacks "${1:-units-and-services}")
    [[ ${2:-$stacks} == "$stacks" ]] || settings_differ+=" stacks=${2} (the workflow runs $stacks)"
    record "tests-${1:-units-and-services}"
    ;;
  images) ci/images.sh; record images ;;
  soak)
    shift
    export SOAK_GATE=${SOAK_GATE:-$(workflow_default SOAK_GATE)} SOAK_RATE=${SOAK_RATE:-$(workflow_default SOAK_RATE)}
    echo "soak settings as the workflow gives them: SOAK_GATE=$SOAK_GATE, SOAK_RATE=$SOAK_RATE"
    ci/soak.sh "$@"
    (( $# )) || record soak "soak-gate=$SOAK_GATE soak-rate=$SOAK_RATE"
    ;;
  journeys)
    shift
    ci/journeys.sh "$@"
    (( $# )) || record journeys "${ASKJOOBY_API_KEY:+live-chats=run}"
    ;;
  zap)
    shift
    zap "$@"
    for setting in ZAP_THREADS ZAP_RULE_MINUTES ZAP_SCAN_MINUTES; do
      [[ ${!setting} == "$(workflow_env "$setting")" ]] || settings_differ+=" $setting=${!setting}"
    done
    (( $# )) || record zap "zap-threads=$ZAP_THREADS zap-rule=$ZAP_RULE_MINUTES zap-scan=$ZAP_SCAN_MINUTES"
    ;;
  all)
    run_job lint
    run_job build
    run_job journeys
    run_job images
    run_job tests units-and-services "$(workflow_stacks units-and-services)"
    run_job tests pen-test "$(workflow_stacks pen-test)"
    run_job soak
    run_job zap
    run_job codeql
    ;;
  *) awk 'NR > 1 && /^#/ { print; next } NR > 1 { exit }' "$0"; exit 2 ;;
esac
