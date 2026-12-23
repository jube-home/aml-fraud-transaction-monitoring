---
layout: default
title: Running the Pipeline Locally
nav_order: 14
parent: Developers
---

# Running the Pipeline Locally

Every job of the pipeline is a script in the `ci` folder, and the workflows only call those scripts. So a job can be run on your own machine, in the console, with the same filters, the same services and the same shard plan as on GitHub, and a change that passes here passes there. A failed run on GitHub is paid for by the minute, so the whole job is run here before a change is pushed, never only the tests that failed last time. The stages and what each one checks are described on [Code Review Pipeline](../CodeReviewPipeline/index.md), and the tests themselves under [Testing](../Testing/index.md).

## Before you start

* Docker is running, and the .NET 10 SDK and Python 3 are on the path. `zizmor` (`pipx install zizmor`) is optional: without it the workflow security lint is skipped and says so.
* The development stack is down for `zap` and `all`, because the compose services keep their fixed container names (`jube`, `postgres`, `resp`).
* Port 6379 is free for `develop`, because the tests of that job connect to `localhost:6379`.
* Memory for `tests`, which runs three stacks side by side. On a smaller machine run `ci/local.sh tests units-and-services 1` for one stack at a time.
* Every command is run from the repository root. Stacks and containers are removed when a job ends; the results stay in `.ci`.

## The gate on GitHub

The whole gate runs on GitHub as the `Pull request gate` workflow (`pull-request.yml`) for every pull request into `master`, and by hand with `gh workflow run pull-request.yml --ref develop`. A repository variable that names a runner (`CI_RUNNER_SMALL`, `CI_RUNNER_MEDIUM`, `CI_RUNNER_LARGE`, `CI_RUNNER_SOAK`, `CI_RUNNER_ZAP`) may be no larger than 16 vCPU, or the run fails before any job starts. Only the weekly Trivy scan runs on a flex runner, the cheaper tier that may wait for spare capacity.

The jobs run as a ladder in the order of cost, so that a failure costs what ran up to it and not the hours that would have followed. The cheap jobs run first and together: the unit tests, the journeys, the images that ZAP needs, CodeQL and the Vue and Helm checks. The unit, service and pen test suites start when the unit tests, the journeys, the images and the Vue and Helm checks have passed, and CodeQL runs beside them so that a finding never hides what the tests have to say. The soak starts when the tests and CodeQL have passed, and the ZAP passes, the most expensive jobs, start only when the images, the soak and the journeys have passed. The tests come before the soak although they cost more, because they fail far more often. The gate fails when any job fails, and the evidence says which later jobs did not run.

The ruleset on `master` requires the `gate` check at the end of the workflow. CodeQL uploads its analysis for the pull request and the job fails on any alert GitHub holds open for it, warnings included (`CODEQL_FAIL_LEVEL=error` limits it to errors); a false positive is dismissed in GitHub with its reason and stays dismissed. A branch that is not `develop`, a hotfix for instance, has no lighter gate until one is written for it.

## What to run before a push

| You are pushing                                   | Run                         | What it covers                                                                                         |
|---------------------------------------------------|-----------------------------|--------------------------------------------------------------------------------------------------------|
| A change to a workflow or a script in `ci`        | `ci/local.sh lint`          | `actionlint` and `zizmor` over the workflows, and a syntax check of every CI script                    |
| Anything that goes into `develop`                 | `ci/local.sh ready develop` | The `Develop` workflow: lint, a Release build, and the `Category=Unit` tests against a Redis on 6379   |
| The pull request from `develop` into `master`     | `ci/local.sh ready master`  | The whole gate: lint, build, both test suites, the soak, the journeys, the images, ZAP and CodeQL      |

`ready` stops at the first job that fails and exits non-zero, so it can be left running and read when it ends. The jobs it runs are the ones below, and each can be run on its own.

## The jobs

| Command                                | What it runs                                                                                                                                               | Where the output goes                 |
|----------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------|---------------------------------------|
| `ci/local.sh lint`                     | `actionlint` and `zizmor` over `.github/workflows`, `bash -n` over every shell script and a byte compile of every Python script                            | The console                           |
| `ci/local.sh develop`                  | The `Develop` workflow's checks: lint, `dotnet build -c Release -p:SkipClientBuild=true`, then `dotnet test --filter "Category=Unit"` with a Redis container on 6379 and the processor share the workflow sets | The console                           |
| `ci/local.sh build`                    | `ci/build.sh`: compiles once, publishes the application with its client, plans the test shards and snapshots the migrated database every stack restores from | `.ci/`                                |
| `ci/local.sh tests [suite] [n]`        | The planned shards of `units-and-services` (the default) or `pen-test`, `n` side by side (default 3), each on a stack of its own; failed tests are retried once | `.ci/results/<suite>-<shard>/` and the log beside it |
| `ci/local.sh images`                   | `ci/images.sh`: builds the four images the ZAP stack runs                                                                                                   | The local Docker image store          |
| `ci/local.sh journeys`                 | `ci/journeys.sh`: the Playwright stack suite in a real browser against one stack. With `ASKJOOBY_API_KEY` in the environment a second, live Ask Jooby pass follows | `.ci/journeys/`                       |
| `ci/local.sh soak [knee]`              | `ci/soak.sh`: the soak on stack 41, or with `knee` the calibration of its rate. Run by hand it defaults to `SOAK_GATE=report`; the workflow's default is `enforce` | `.ci/soak/`                           |
| `ci/local.sh zap [pass...]`            | Stands up the ZAP stack, runs the passes (every pass of the workflow's matrix by default), gates them against `.github/zap/accepted.json` and tears it down  | `.ci/zap/`, with `evidence.md`        |
| `ci/local.sh codeql`                   | The CodeQL analysis over the committed files, then `.github/codeql/gate.py`, which fails on warnings as well as errors; needs the CodeQL command line                                                  | `.ci/codeql/`                         |
| `ci/local.sh all`                      | `lint`, `build`, both suites, `soak`, `journeys`, `images`, every `zap` pass and `codeql`                                                                    | As each job                           |

The filters and shard counts are read out of `.github/workflows/pull-request.yml` and `.github/workflows/develop.yml`, so they cannot drift from what runs on GitHub. `ZAP_FRESH_STACK=1` gives every ZAP pass a stack of its own, as GitHub does; without it the passes share one and meet whatever the pass before did to the data.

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
* Secrets and variables: the journeys' live pass needs `ASKJOOBY_API_KEY`, and the repository variables (`SOAK_GATE`, `ZAP_GATE`, `SOAK_RATE`, the `CI_RUNNER_*` sizes) apply only on GitHub.
* A clean checkout: GitHub builds from a fresh clone, so untracked and ignored files here can make a job pass that fails there. Run `git status` first, and for a final check clone the commit into a new folder and run the job in that.
* CodeQL needs its command line installed (put it on the path or set `CODEQL`). Where it is missing the job prints that it is skipping the analysis and still exits successfully, so a skipped CodeQL is read as not run, never as passed.
