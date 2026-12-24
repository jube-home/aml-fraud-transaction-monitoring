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
* Memory for `tests`, which runs three stacks side by side. On a smaller machine run `ci/local.sh tests units-and-services 1` for one stack at a time.
* Every command is run from the repository root. Stacks and containers are removed when a job ends; the results stay in `.ci`.

## The gate on GitHub

The whole gate runs on GitHub as the `Pull request gate` workflow (`pull-request.yml`) for every pull request into `master`, and by hand with `gh workflow run pull-request.yml --ref develop`. A repository variable that names a runner (`CI_RUNNER_SMALL`, `CI_RUNNER_MEDIUM`, `CI_RUNNER_LARGE`, `CI_RUNNER_SOAK`, `CI_RUNNER_ZAP`) may be no larger than 16 vCPU, or the run fails before any job starts. Only the weekly Trivy scan runs on a flex runner, the cheaper tier that may wait for spare capacity.

The jobs run as a ladder in the order of cost, so that a failure costs what ran up to it and not the hours that would have followed. The cheap jobs run first and together: the unit tests, the journeys, the images that ZAP needs, CodeQL and the Vue and Helm checks. The unit, service and pen test suites start when the unit tests, the journeys, the images and the Vue and Helm checks have passed, and CodeQL runs beside them so that a finding never hides what the tests have to say. The soak starts when the tests and CodeQL have passed, and the ZAP passes, the most expensive jobs, start only when the images, the soak and the journeys have passed. The tests come before the soak although they cost more, because they fail far more often. The gate fails when any job fails, and the evidence says which later jobs did not run.

The ruleset on `master` requires the `gate` check at the end of the workflow. CodeQL uploads its analysis for the pull request and lists the alerts GitHub holds open for it. The repository variable `CODEQL_GATE` decides what follows: `report`, the default, lists them and passes, and `enforce` fails the job on any of them, warnings included (`CODEQL_FAIL_LEVEL=error` limits it to errors). GitHub does not read `.github/codeql/accepted.json`, so under `enforce` a false positive is dismissed in GitHub with its reason and stays dismissed. A branch that is not `develop`, a hotfix for instance, has no lighter gate until one is written for it.

## What to run before a push

| You are pushing                                   | Run                         | What it covers                                                                                         |
|---------------------------------------------------|-----------------------------|--------------------------------------------------------------------------------------------------------|
| A change to a workflow or a script in `ci`        | `ci/local.sh lint`          | `actionlint` and `zizmor` over the workflows, a syntax check of every CI script, and the order of the gate's jobs (`ci/wiring.py`) |
| Anything that goes into `develop`                 | `ci/local.sh ready develop` | The `Develop` workflow: lint, a Release build, and the `Category=Unit` tests against a Redis on 6379   |
| The pull request from `develop` into `master`     | `ci/local.sh ready master`  | Every job of the gate: the unit tests, lint, build, the journeys, the images, both test suites, the soak, ZAP, CodeQL, Vue and Helm, then the verdict |

`ready` stops at the first job that fails and exits non-zero, so it can be left running and read when it ends. The jobs it runs are the ones below, and each can be run on its own.

A push is safe only when `ci/local.sh verdict` says so. Every job that passes, run whole and with `CI=true`, leaves a record in `.ci/ready` of the commit, the tree of files it ran on and whether the working tree was clean. The verdict runs nothing: it reads the list of jobs from the workflow and accepts a record only when it is for the files of `HEAD` and the working tree was clean, so one changed file after a job ran makes that job stale, and a change to the commit message alone does not. It prints each job as passed, not run, stale or unpinned, then what no run on this machine covers, and exits non-zero unless every job passed. A job run with arguments of its own (one ZAP pass, one journey, the soak's `knee`) leaves no record, and neither does a job whose tool is missing. `ready master` ends with the verdict.

## The jobs

| Command                                | What it runs                                                                                                                                               | Where the output goes                 |
|----------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------|---------------------------------------|
| `ci/local.sh lint`                     | `actionlint` and `zizmor` over `.github/workflows`, `bash -n` over every shell script, a byte compile of every Python script, and `ci/wiring.py`, which fails when a job of the gate does not wait for the jobs it must, the gate does not list a job, or a job has no command here | The console                           |
| `ci/local.sh develop`                  | The `Develop` workflow's checks: lint, `dotnet build -c Release -p:SkipClientBuild=true`, then `dotnet test --filter "Category=Unit"` with a Redis container on 6379 and the processor share the workflow sets | The console                           |
| `ci/local.sh build`                    | `ci/build.sh`: compiles once, publishes the application with its client, plans the test shards and snapshots the migrated database every stack restores from | `.ci/`                                |
| `ci/local.sh tests [suite] [n]`        | The planned shards of `units-and-services` (the default) or `pen-test`, `n` side by side (default 3), each on a stack of its own; failed tests are retried once | `.ci/results/<suite>-<shard>/` and the log beside it |
| `ci/local.sh images`                   | `ci/images.sh`: builds the four images the ZAP stack runs                                                                                                   | The local Docker image store          |
| `ci/local.sh journeys [arguments]`     | `ci/journeys.sh`: the Playwright stack suite in a real browser against one stack, pinned to as many processors as the workflow's runner for the job has (4). Arguments go to Playwright, for instance `caseChaos.spec.ts --repeat-each 5`. With `ASKJOOBY_API_KEY` in the environment a second, live Ask Jooby pass follows | `.ci/journeys/`                       |
| `ci/local.sh soak [knee]`              | `ci/soak.sh`: the soak on stack 41, or with `knee` the calibration of its rate. Run by hand it defaults to `SOAK_GATE=report`; the workflow's default is `enforce` | `.ci/soak/`                           |
| `ci/local.sh zap [pass...]`            | Stands up the ZAP stack, runs the passes (every pass of the workflow's matrix by default), gates them against `.github/zap/accepted.json` and tears it down  | `.ci/zap/`, with `evidence.md`        |
| `ci/local.sh codeql`                   | The CodeQL analysis over the committed files, then `.github/codeql/gate.py`, which lists what `accepted.json` does not explain and, with `CODEQL_GATE=enforce`, fails on it, warnings as well as errors; needs the CodeQL command line                                                | `.ci/codeql/`                         |
| `ci/local.sh verdict`                  | Nothing: reads `.ci/ready` and says whether every job of the gate has passed on the files of `HEAD`                                                        | The console                           |
| `ci/local.sh all`                      | `lint`, `build`, `journeys`, `images`, both suites, `soak`, every `zap` pass and `codeql`, in the order of the workflow's ladder                             | As each job                           |

The filters and shard counts are read out of `.github/workflows/pull-request.yml` and `.github/workflows/develop.yml`, so they cannot drift from what runs on GitHub. `ZAP_FRESH_STACK=1` gives every ZAP pass a stack of its own, as GitHub does; without it the passes share one and meet whatever the pass before did to the data.

`CI_CPUSET` (a processor list as `taskset` takes it, `0-3` for instance) pins a command, the containers of its stacks, its Jube.App and its browser to those processors, which is how a runner of 4 vCPU is stood in for on a larger machine. The journeys are pinned without it; `CI_CPUSET=all` leaves them unpinned, and the verdict does not accept such a run.

## How long it takes

On a 16 core workstation, roughly: `develop` about ten minutes, the pen test suite about twenty minutes, the journeys about eight, the soak about half an hour, the unit and service suites about fifty minutes with three stacks side by side, and ZAP between two and two and a half hours for all its passes. `ready master` is a job for a quiet machine and some hours.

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

* The runners: GitHub's are Blacksmith machines of 2, 4 or 16 vCPU, shards each have a machine, while here the shards share one machine and take a share of its processors.
* Secrets and variables: the journeys' live pass needs `ASKJOOBY_API_KEY`, and the repository variables (`SOAK_GATE`, `ZAP_GATE`, `SOAK_RATE`, `CODEQL_GATE`, `CODEQL_FAIL_LEVEL`, the `CI_RUNNER_*` sizes) apply only on GitHub. `CODEQL_GATE` is read from the environment here and defaults to `report`, as the workflow does.
* What GitHub holds: the code scanning alerts and their dismissals, and the ruleset of `master`. With `CODEQL_GATE=enforce` the local command lists the entries of `accepted.json`, each of which must be dismissed in GitHub before the push.
* A clean checkout: GitHub builds from a fresh clone, so untracked and ignored files here can make a job pass that fails there. Run `git status` first, and for a final check clone the commit into a new folder and run the job in that.
* CodeQL needs its command line installed (put it on the path or set `CODEQL`). Where it is missing the job prints that it is skipping the analysis and still exits successfully, so a skipped CodeQL is read as not run, never as passed.
