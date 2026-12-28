---
layout: default
title: Running the Pipeline Locally
nav_order: 14
parent: Developers
---

# Running the Pipeline Locally

Every job of the pipeline is a script in the `ci` folder, and the workflows only call those scripts. So a job can be run on your own machine, in the console, with the same filters, the same services and the same shard plan as on GitHub, and a change that passes here passes there. A failed run on GitHub is paid for by the minute, so the whole job is run here before a change is pushed, never only the tests that failed last time. The stages and what each one checks are described on [Code Review Pipeline](../CodeReviewPipeline/index.md), and the tests themselves under [Testing](../Testing/index.md).

## Before you start

* Docker is running, and the .NET 10 SDK and Python 3 are on the path. `zizmor` (`pipx install zizmor`) is optional: without it the workflow security lint is skipped and says so. PyYAML (`pip install pyyaml`) is needed by `ci/wiring.py`, which `lint` runs.
* The development stack is down for `zap` and `all`, because the compose services keep their fixed container names (`jube`, `postgres`, `resp`).
* Port 6379 is free for `develop`, because the tests of that job connect to `localhost:6379`.
* `systemd-run --user` (a systemd user session), which gives each job the runner's memory, and `taskset`, which gives it the runner's processors. Node of the major the job's workflow sets up: 24 for `build` and `journeys`, 22 for `vue`. When the Node on the path is another major, `ci/node.sh` installs the newest release of the wanted major from nodejs.org into `~/.cache/jube-ci/node`, checks it against the published checksums, and puts it first on the path for that job; the system Node is not touched. If that fails, the job is refused, or with `LOCAL_CI_ALLOW_MISSING=node` run and reported as not checked, with the reason; such a job writes no record, so `verdict` stays NOT SAFE until a machine with that Node major has run it.
* Memory for `tests`, which runs two stacks side by side, as one runner of the workflow does. On a smaller machine run `ci/local.sh tests units-and-services 1` for one stack at a time.
* Every command is run from the repository root. Stacks and containers are removed when a job ends; the results stay in `.ci`.

## The gate on GitHub

The whole gate runs on GitHub as the `Gate` workflow (`pull-request.yml`) for every pull request into `master`, and by hand with `gh workflow run pull-request.yml --ref develop`. The runners are Sengi machines of 2, 4 or 8 vCPU, named by the defaults in the workflows (`sengi-basic-2-ubuntu-2404`, `sengi-basic-4-ubuntu-2404`, `sengi-basic-8-ubuntu-2404`), and no repository variable is set. A repository variable that names a runner (`CI_RUNNER_SMALL`, `CI_RUNNER_MEDIUM`, `CI_RUNNER_LARGE`, `CI_RUNNER_UNITS`, `CI_RUNNER_SOAK`, `CI_RUNNER_ZAP`) may be no larger than 8 vCPU, or the run fails before any job starts. The account runs at most 32 vCPU at once and the jobs beyond that queue.

The jobs run as a ladder in the order of cost, so that a failure costs what ran up to it and not the hours that would have followed. The cheap jobs run first and together: the unit tests, the journeys, the images that ZAP needs, CodeQL and the Vue and Helm checks. The unit, service and pen test suites start when the unit tests, the journeys, the images and the Vue and Helm checks have passed, and CodeQL runs beside them so that a finding never hides what the tests have to say. The soak starts when the tests and CodeQL have passed, and the ZAP passes, the most expensive jobs, start only when the images, the soak and the journeys have passed. The tests come before the soak although they cost more, because they fail far more often. The gate fails when any job fails, and the evidence says which later jobs did not run.

The ruleset on `master` requires the `Gate` check at the end of the workflow. CodeQL uploads to GitHub code scanning only what the gate accepts: `ci/codeql-filter.py` first removes the findings a `// codeql[rule-id]` comment suppresses, and `.github/codeql/gate.py` then fails the job on any finding left, on a comment with no entry in `.github/codeql/accepted.json` and on an entry whose comment is gone. The repository variable `CODEQL_GATE` decides what follows: `report`, the default, lists them and passes, and `enforce` fails the job. A branch that is not `develop`, a hotfix for instance, has no lighter gate until one is written for it.

## What to run before a push

| You are pushing                                   | Run                         | What it covers                                                                                         |
|---------------------------------------------------|-----------------------------|--------------------------------------------------------------------------------------------------------|
| A change to a workflow or a script in `ci`        | `ci/local.sh lint`          | `actionlint` and `zizmor` over the workflows, a syntax check of every CI script, and the order of the gate's jobs (`ci/wiring.py`) |
| The pull request from `develop` into `master`     | `ci/local.sh ready master`  | Every job of the gate: the unit tests, lint, build, the journeys, the images, both test suites, the soak, ZAP, CodeQL, Vue and Helm, then the verdict |

`ready` stops at the first job that fails and exits non-zero, so it can be left running and read when it ends. The jobs it runs are the ones below, and each can be run on its own.

A push is safe only when `ci/local.sh verdict` says so. Every job that passes, run whole and with `CI=true`, leaves a record in `.ci/ready` of the commit, the tree of files it ran on, whether the working tree was clean and what it ran on: `runner` (the label), `vcpu`, `cpus` (the processors), `mem` (the memory limit), `peak` (the most memory the job and its containers used), `elapsed` (minutes against the workflow's timeout), `tz`, `node`, `dotnet` and `pin` (`derived`, or `manual` when `CI_CPUSET` was given), and `short` when this machine has fewer processors than the runner. The verdict runs nothing: it reads the list of jobs from the workflow and accepts a record only when it is for the files of `HEAD`, the working tree was clean and the pin is there and is no wider than the runner's now, so one changed file after a job ran makes that job stale, a change of runner in a workflow makes the old record unpinned, and a change to the commit message alone does not. It prints each job as passed, not run, stale or unpinned (`cpus=all`, more processors than the runner, or no memory limit), then what no run on this machine covers, and exits non-zero unless every job passed. A job run with arguments of its own (one ZAP pass, one journey, the soak's `knee`) leaves no record, and neither does a job whose tool is missing. A record is also refused, and the job fails, when a container of the job started without the job's processors and memory, when the peak memory passed 85% of the runner's, or when the longest leg of the job (a ZAP pass, one machine's batch of a suite, one CodeQL language, otherwise the whole command) plus the runner's overhead for checkout, setup and artifact transfer (`ci/wiring.py` holds it per job: 15 minutes for `zap`, 8 for `tests` and `journeys`, 6 for `soak`, 5 for `build`, `images` and `codeql`, 4 for `vue` and `develop`, 2 for the rest) passed 85% of its `timeout-minutes` (more than 60% is a warning). The leg times are printed when the job ends, and a leg of more than 100 minutes also prints `warning: close to the 2 hour limit that Sengi applies on the free tier`. The command as a whole is stopped at its `timeout-minutes` multiplied by its legs, which `ci/wiring.py` reads from the workflow (the passes of the ZAP matrix, the units and pen test machines, the CodeQL languages), so a job that the workflow runs as many sequential legs is not stopped at one leg's timeout. `ready master` ends with the verdict.

## The jobs

| Command                                | What it runs                                                                                                                                               | Where the output goes                 |
|----------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------|---------------------------------------|
| `ci/local.sh lint`                     | `actionlint` and `zizmor` over `.github/workflows`, `bash -n` over every shell script, a byte compile of every Python script, and `ci/wiring.py`, which fails when a job of the gate does not wait for the jobs it must, the gate does not list a job, or a job has no command here | The console                           |
| `ci/local.sh develop`                  | The gate's `units` job: lint, `dotnet build -c Release -p:SkipClientBuild=true`, then `dotnet test --filter "Category=Unit"` with a Redis container on 6379 and the processor share the workflow sets | The console                           |
| `ci/local.sh build`                    | `ci/build.sh`: compiles once, publishes the application with its client, plans the test shards and snapshots the migrated database every stack restores from | `.ci/`                                |
| `ci/local.sh tests [suite] [n]`        | The planned shards of `units-and-services` (the default) or `pen-test`, `n` side by side (default: the stacks per machine the workflow sets, two), each on a stack of its own; failed tests are retried once | `.ci/results/<suite>-<shard>/` and the log beside it |
| `ci/local.sh images`                   | `ci/images.sh`: builds the four images the ZAP stack runs                                                                                                   | The local Docker image store          |
| `ci/local.sh journeys [arguments]`     | `ci/journeys.sh`: the Playwright stack suite in a real browser against one stack, pinned like every job (below). Arguments go to Playwright, for instance `caseChaos.spec.ts --repeat-each 5`. With `ASKJOOBY_API_KEY` in the environment a second, live Ask Jooby pass follows | `.ci/journeys/`                       |
| `ci/local.sh soak [knee]`              | `ci/soak.sh`: the soak on stack 41, or with `knee` the calibration of its rate. `SOAK_GATE` and `SOAK_RATE` default to the workflow's own defaults (`enforce`, 100) and are printed; pass the repository variable's value to run as GitHub does | `.ci/soak/`                           |
| `ci/local.sh zap [pass...]`            | Stands up the ZAP stack with the workflow's `ZAP_THREADS`, `ZAP_RULE_MINUTES` and `ZAP_SCAN_MINUTES`, runs the passes (every pass of the workflow's matrix by default), gates them against `.github/zap/accepted.json` and tears it down  | `.ci/zap/`, with `evidence.md`        |
| `ci/local.sh codeql`                   | The CodeQL analysis over the committed files, or over the tree named by `CODEQL_REF`, then `ci/codeql-filter.py` and `.github/codeql/gate.py`, which lists any finding left, any suppressing comment with no entry in `accepted.json` and any entry with no comment, and with `CODEQL_GATE=enforce` fails on them; needs the CodeQL command line; its databases are built under `~/.cache/jube-ci`, on disk as on a runner, because a temporary directory held in memory is charged to the job's memory limit                                                | `.ci/codeql/`                         |
| `ci/local.sh pins`                     | Nothing: prints each command's runner label, vCPU, memory, timeout, legs, overhead, the Node major its workflow sets up and the processors it takes here | The console                           |
| `ci/local.sh verdict`                  | Nothing: reads `.ci/ready` and says whether every job of the gate has passed on the files of `HEAD`                                                        | The console                           |
| `ci/local.sh all`                      | `lint`, `build`, `journeys`, `images`, both suites, `soak`, every `zap` pass and `codeql`, in the order of the workflow's ladder                             | As each job                           |

The filters and shard counts are read out of `.github/workflows/pull-request.yml`, so they cannot drift from what runs on GitHub. `ZAP_FRESH_STACK=1` gives every ZAP pass a stack of its own, as GitHub does; without it the passes share one and meet whatever the pass before did to the data.

## The soak's statistics

The soak leaves `.ci/soak/stats.json`, written last by `ci/soak_report.py` whether the soak passed or failed, and uploaded by the soak job as the `soak-stats` artifact (the whole of `.ci/soak` goes up as `soak-results`). It holds the run's figures as plain arrays for a page to draw from, and is regenerated from the files of the run by `python3 ci/soak_report.py .ci/soak`, byte for byte the same each time. A failure of the report warns and never fails the soak.

| Section | What it holds |
| --- | --- |
| `schema`, `version`, `origin_utc`, `units` | The schema name and version (1), the time of the first request, and the unit of every series. Times are seconds from the first request, so a probe before the load has a negative time |
| `run` | The shape: rate, peak rate, phase seconds, `runner_shape` (for example `8 vCPU, 32 GB`), processors, memory, commit, runner, pin and gate modes |
| `phase_bounds` | Start and end of warmup, steady, peak, recovery and drain as seconds from the first request |
| `latency_histogram` | `edges_ms`: 61 fixed log-spaced edges from 0.1 ms, three to the octave, the same for every phase and every run |
| `phases.<phase>` | Seconds, configured rate, dispatched, completed, achieved a second, counts by outcome, latency minimum, p50, p90, p95, p99, p99.9 and maximum of the completed requests, `latency_histogram_counts` (one count per bin, plus those below the first and at or above the last edge), `latency_series` (count, p50, p95 and p99 per 10 seconds as parallel arrays) and `throughput_series` (completed requests in each second from `t0`) |
| `memory` | Per process, parallel arrays by probe label: live bytes after a forced collection, working set, generation 2, large object heap, committed and private bytes, threads, timers and handles, and the probes that failed |
| `database_sessions` | Sessions every 10 seconds by state, by application and state, the total, the checkpoint snapshots Z and C and the pool's own gauges by minute |
| `reconciliation` | Sent, answered ok, accepted (2xx seen by the server), processed and archived, the queue drops and the archive backlog at the end |
| `judges` | The checks of the soak and of each family with their limits, the families' own statistics and the figures reported but not judged |
| `omitted` | What an input that is missing left out, each with its reason |

## Pinned to the runner

Every job command is pinned to the runner the workflow names for it, because a job that passes on sixteen free processors can fail on four. `ci/wiring.py pins` reads each job's `runs-on` (`${{ vars.CI_RUNNER_X || 'sengi-basic-4-ubuntu-2404' }}`), turns the label into vCPU and memory (4 GB a vCPU: 2 and 8, 4 and 16, 8 and 32) and reads the job's `timeout-minutes`, the Node major it sets up, its number of legs and its overhead; a label it cannot read is an error. `ci/local.sh pins` prints the result. To run as a repository variable would change a runner, pass the variable of the same name, for instance `CI_RUNNER_MEDIUM=sengi-basic-8-ubuntu-2404 ci/local.sh vue`. The `develop` command takes the gate's `units` job, and `lint` the gate's `lint` job.

The command runs itself again under `taskset` on that many processors, inside a systemd user scope with `MemoryMax` of the runner's memory and `MemorySwapMax=0`, so everything it starts on the host (dotnet, Node, Chromium, Jube.App, the load generator, CodeQL) has both limits. The processors are taken slowest core first, the two threads of a core together, so that this machine is the harsher of the two: on this machine 2 vCPU is `1,9`, 4 is `1,9,3,11`, 8 is the four slow cores and 16 is all of it. `LOCAL_CI_CPU_ORDER` (a list) replaces the order. `AllowedCPUs` is not used: the user manager here is not given the cpuset controller and ignores it without an error.

Containers do not inherit either limit, so every container a job starts is given `--cpuset-cpus` and `--memory` (with `--memory-swap` equal, so no swap): the stacks of `ci/stack.sh`, the Redis of `develop`, the ZAP container and the ZAP compose stack (an override file written to `.ci/pin/compose.yml`). The limit of memory is a ceiling for each group, the host's scope and each container, not one envelope, so `ci/pin-watch.sh` runs beside the job, checks the processors and memory of every container the job starts, adds up the memory of the scope and the containers every five seconds and keeps the highest total in `.ci/pin/`. `ci/describe.sh` prints the processors, model, memory, disk, time zone, locale and tool versions at the start of every job and keeps them in `.ci/pin/<job>.describe`.

Every pinned job runs under `systemd-inhibit` so that the workstation does not suspend or idle while it works, and the container watcher fails the record if the clock jumps by more than a minute, because a suspended run measures nothing: the timers keep the wall clock and the soak's requests time out on waking.

Beyond processors and memory: `TZ=UTC`, `LANG=C.UTF-8` and `LC_ALL=C.UTF-8` for every job; the clean clones of `develop` and `vue` are made under `.ci/work` and not the memory disk in `/tmp`; the journeys run `npm ci` unless `node_modules` exists or the job is pinned here, so a pinned run keeps `Jube.App/Vue/node_modules`; MSBuild node reuse and the shared compiler are switched off so that a build runs on the job's own processors; the Node major of the job's workflow is required.

`CI_CPUSET` given by hand (a processor list as `taskset` takes it, `0-3` for instance) replaces the derived processors, is recorded as `pin=manual` and is accepted by the verdict only when it names no more processors than the runner has. `CI_CPUSET=all` leaves a job unpinned and the verdict does not accept such a run. The commands that direct others (`all`, `ready`, `verdict`, `pins`) are never pinned themselves, and each job they start derives its own pin.

`ci/local.sh lint` also guards the wiring in `ci/wiring.py`: every job of `pull-request.yml`, `trivy.yml` and the workflows they call has a `runs-on` of the form above with a size it knows and a `timeout-minutes`; every `CI_RUNNER_*` variable is in `ci/runner-cap.sh` and in the `env` of the `changes` job; every job has a local command with a pin or is named as not covered; every `docker run` and compose `up` in `ci/*.sh` and `.github/zap/*.sh` carries the job's processors; and the settings the workflow gives a job (`ZAP_THREADS`, `ZAP_RULE_MINUTES`, `ZAP_SCAN_MINUTES`, `SOAK_GATE`, `SOAK_RATE`) are passed through by `ci/local.sh`.

## How long it takes

On a 16 core workstation, roughly: `develop` about ten minutes, the pen test suite about twenty minutes, the journeys about eight, the soak about half an hour, the unit and service suites about fifty minutes with two stacks side by side, and ZAP between two and two and a half hours for all its passes. `ready master` is a job for a quiet machine and some hours.

## Running one class against a stack of its own

A test that needs Postgres or RESP runs against a stack that `ci/stack.sh` starts and removes, never against a shared database:

```bash
export CI_CONFIGURATION=Debug
ci/stack.sh up 7
eval "$(ci/stack.sh env 7)"
dotnet test Jube.Tests --no-build --filter "FullyQualifiedName~SomeTestClass"
ci/stack.sh down 7
```

`CI_CONFIGURATION` is the build the stack boots (`Release` unless it is set), so set it to the configuration you built. The stack keeps its state under `.ci/state`, and `CI_STATE` and `CI_SNAPSHOT` move it. Filter on exact class names, because a broad filter runs for a long time. A stack number is only a name: the low numbers are the test shards, 41 is the soak and 42 the journeys, so pick another for a run of your own.

## Reading a failure

A shard's output is `.ci/results/<suite>-<shard>.log` and its results are `first-run.trx` in the folder of the same name. A test that failed is run again once, and the names that still fail, with the first lines of their errors, are printed at the end of the shard. The first run is kept in `first-run.trx`, so a test that failed and then passed on the retry is still visible there.

## What still differs from GitHub

* The runners: GitHub's are Sengi machines of 2, 4 or 8 vCPU, and two shards share each test machine and take four processors apiece, while here every shard shares this one machine and takes a share of its processors. Every job is pinned to its runner's processors and memory, but the speed of a runner's processors, whether a vCPU is a thread or a core, the Docker daemon and kernel sharing the job's processors on a runner, Chromium's view of every processor, and Ubuntu against this machine's operating system are not reproduced.
* Secrets and variables: the journeys' live pass needs `ASKJOOBY_API_KEY`, and the repository variables (`SOAK_GATE`, `ZAP_GATE`, `SOAK_RATE`, the `CI_RUNNER_*` sizes) apply only on GitHub. `CODEQL_GATE` is read from the environment here and defaults to `report`, the value the CodeQL job of the workflow sets.
* What GitHub holds: the code scanning alerts and the ruleset of `master`. A finding suppressed by a comment never reaches GitHub, because the filter removes it before the upload, so nothing is dismissed there by hand, and the push to `master` uploads the analysis that closes the alerts an earlier one opened.
* A clean checkout: GitHub builds from a fresh clone, so untracked and ignored files here can make a job pass that fails there. Run `git status` first, and for a final check clone the commit into a new folder and run the job in that.
* CodeQL needs its command line installed (put it on the path or set `CODEQL`). Where it is missing the job prints that it is skipping the analysis and still exits successfully, so a skipped CodeQL is read as not run, never as passed.
