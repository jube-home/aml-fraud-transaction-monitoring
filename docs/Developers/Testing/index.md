---
layout: default
title: Testing
nav_order: 7
has_children: true
parent: Developers
---

# Testing

To test the platform by hand, start with the [Manual Testing Guide](ManualTestingGuide.md): how to rebuild and start,
who to sign in as, and an ordered checklist with the expected result of each step.

A catalogue of the automated test suite, grouped by platform area. Each page covers one area, with a table per test
class listing every test and what it verifies. The catalogue is a statement of behaviour as much as of coverage: a test
named here is a guarantee the platform makes, so the tables double as a fine-grained functional specification of the
areas they cover.

Each class entry states the fully qualified test class, the number of tests, and where applicable the test category and
the xunit collection. A Kind of Fact is a single scenario; Theory is data-driven and runs once per supplied case, so the
real execution count is higher than the number of rows.

The categories partition the suite by the infrastructure a test needs. Unit tests run against no external services.
Service tests run against a real Postgres database and, where relevant, a real Redis cache. PenTest tests exercise the
running HTTP surface adversarially. AskJooby tests cover the agent layer, and Volume tests exercise bulk data paths.

Every test class carries a Category, on itself or on a base class, because the continuous integration filters select by
category and a class with none runs in no gate; `TestClassCategoryConventionTests` fails when a concrete test class has
none. Tag a class Unit when it needs no database, Redis, network or external program, and Service otherwise.

Service tests normally run as the superuser that owns the test database, which ignores grants. The tests of Preservation
and of the Process services run their system under test as the restricted application role instead when
`JubeTestApplicationConnectionString` names a login with that role's grants: the role holds SELECT, INSERT and UPDATE on
every table and no DELETE, exactly as `Jube.Cluster/database.sh` creates it, so a physical delete the application is not
allowed to run fails the test with SQLSTATE 42501 as it would in a deployment.
`Jube.Tests/Infrastructure/DatabaseFixture/RestrictedApplicationRole.sql` applies the grants to a migrated test
database, `JubeTestConnectionString` stays the superuser that seeds data and cleans up, and
`JubeTestApplicationConnectionString` is the same database as the restricted login. The script grants no DELETE at all,
as `database.sh` does, and `NoPhysicalDeleteByApplicationRoleConventionTests` fails if either script grants it to the
application role or if any application code outside the documented erasure and retention purge code issues a DELETE, in
LINQ or raw SQL.

A test must pass on a busy machine without a second attempt, so the suite keeps timing out of its results in five ways.
The test host raises the thread pool's minimum to 256 threads when the assembly loads (`TestThreadPoolFloor`), and
start-up never lowers a minimum already in place, so a burst of blocking work does not stall a Redis call, a rule's
execution limit or an HTTP time limit of another test. A class that asserts a bound on elapsed time of five seconds or
less, or that depends on a product time limit of five seconds or less, belongs to the `WallClock` collection, which runs
alone after the parallel collections. A class that measures the heap of the whole process, which every test running beside it would add to, belongs to the `DatabaseExclusive` collection, which holds the database fixture and also runs alone after the parallel collections. A wait for something that is expected to happen is given thirty seconds; only a
wait that is expected to expire is short. A fixture releases only what it managed to create, so a failed start is
reported once and not again as a failure of its clean-up. A step of a test's own arrangement or clean-up that can fail
for a passing reason and is safe to repeat, such as opening a connection to Postgres or Redis, seeding or reading back a
key, or binding a loopback port, is retried up to three times through `TransientStep`, and only on the connection and
time-out exceptions named in `TransientFault`; an observation of something that arrives later is polled with
`TransientStep.UntilAsync` or `HoldsAsync` until it holds. The step under test is never retried, and a wrong value still
fails the first time it is read.

The catalogue is kept exact by the suite itself: `TestDocumentationTests` fails the build when a test exists without a
row in these tables, when a documented test no longer exists, or when a class is documented on more than one page.

## Regression of the earlier release

Five pages pin what the platform does on the paths every transaction takes, so that a change which alters established
behaviour fails a test rather than reaching a customer. Each states its expected values from the behaviour of the
previous release, and where the current release deliberately differs it asserts the current behaviour and names the
difference in the table.

| Page                                                                                              | What it pins                                                                                                                                                                                                       |
|---------------------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| [Regression of Ingestion, Request and Response](RegressionIngestion.md)                           | The invoke endpoints, request hardening, payload extraction, the full and partial response members and their order, the inbound queue, counters, callbacks, idempotency and tenant isolation of the invoke routes. |
| [Regression Pipeline](RegressionPipeline.md)                                                      | The stages between a parsed payload and an archived response: abstraction and velocity rules, activation and response elevation, snapshot pinning, replay and the rule parser.                                     |
| [Regression of the workers, queues and cache](RegressionWorkers.md)                               | Archive, activation watcher, counter and case-creation workers, the queues behind them, redelivery behaviour and the cache repositories.                                                                           |
| [Regression of the platform, authentication, configuration and migrations](RegressionPlatform.md) | API keys and tokens, tenancy, permissions, configuration defaults and their overlay, migrations and seeding, approvals and preservation packages.                                                                  |
| [Regression of features, services and endpoints](RegressionFeatures.md)                           | Case events and locks, version history, deletion and undeletion, visualisations, the Exhaustive helpers and the service write contracts.                                                                           |

Where a test is skipped, its reason is stated in the table: a missing seam, or a behaviour left open for a decision.

## Keyboard of the Cases page and the case page

The Playwright spec `Jube.App/Vue/e2e/caseKeyboard.spec.ts` gives every supported key of the Cases page and the case
page a journey of its own, held in `e2e/caseKeyboardLedger.ts`: each registered hot key with no wildcards, so that every
Decide key, every section from G then 1 to G then 8 and every quick slot is pressed separately, each key handled inside
a component, each Escape layer, each key cap that a form or a control shows, and every lightbox's Control and Enter,
Tab, Escape and discard question. Its first four tests fail the run when the source registers a hot key, handles a key
or shows a key cap that has no journey, or when the Keyboard Shortcuts page lists a key that has none. It stubs every
request and runs in the default Playwright run.

## Journeys against a running stack

The Playwright specs under `Jube.App/Vue/e2e-stack` walk the documented flows against a running, migrated and seeded
stack of your own, with the process engine on, the engine heartbeat running, `EnableServiceChangeStream` and
`EnableMockEndpoints` set to True, Ask Jooby off and the demonstration release hook allowed by
`JUBE_HOOK_ALLOWED_HOSTS`. They create, change and close records and use up seeded cases, so run them against a stack
built from an empty database and never against one that holds anything of value. They are not part of the default
Playwright run, whose pages are answered by stubs.

```
cd Jube.App/Vue
JUBE_STACK_BASE_URL=http://127.0.0.1:5001 JUBE_STACK_PASSWORD=<password to set> npx playwright test -c playwright.config.stack.ts
```

The first run changes the seeded `Administrator` password to the one given and gives `Reviewer`, `Supervisor` and
`Analyst` the same password.

The application answers on port 5001 for these journeys, because the seeded demonstration release hook of a held payment
and the defaults of the other mock endpoints name `http://localhost:5001`; on any other port the held payment journey is
refused by its hook.

The pull request gate runs the journeys as a job of their own, `journeys`, through `ci/journeys.sh`: it starts one stack
in the `journeys` profile of `ci/stack.sh` (the published application with its client, a process engine container, the
mock endpoints on), walks every spec against it, and fails the gate on any failed journey. `ci/local.sh journeys` runs
the same script on your machine after `ci/local.sh build`, and leaves the log, the traces of any failure and the
application log in `.ci/journeys`.

With `ASKJOOBY_API_KEY` in the environment, a repository secret in the gate, the script follows the journeys with a live
pass: the stack is restored afresh with Ask Jooby on against that inference backend, and the example chats of
`e2e-stack/askJoobyExamples.ts` are asked through the chat, one per area (models, case workflows, cases, sanctions, a
calculation and the documentation), each passing when the reply carries evidence that can only have come from the
platform. Each is tried up to three times, a model not being deterministic. Without the key the live pass is left out
and the summary says so. `ASKJOOBY_API_ENDPOINT` and `ASKJOOBY_MODEL` override the address and the chat model, which
otherwise are those of `docker-compose.yml`.

| Spec                   | Journeys                                                                                                                                                                                                                                                            |
|------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `models.spec.ts`       | Create, approve and go back with nothing left waiting; an Exhaustive Adaptation with a training data filter; the visualisations of the seeded Case Workflow.                                                                                                        |
| `decide.spec.ts`       | The Decide worked example, including notes, research, an override approved by a second person and a close held for review.                                                                                                                                          |
| `cases.spec.ts`        | Creating a case by hand, the find box, taking over a held case.                                                                                                                                                                                                     |
| `caseKeyboard.spec.ts` | Working a new case from the keyboard: T takes it, a note by Control and Enter pressed twice and research by Enter are each stored once, a status is moved, the checklist is ticked from C, and Control and Enter pressed twice on Close sends one close for review. |
| `paymentHold.spec.ts`  | A payment held at invoke and released with a second approver.                                                                                                                                                                                                       |
| `preservation.spec.ts` | Export from one tenant, import into a new one, take and compare a snapshot.                                                                                                                                                                                         |
| `processes.spec.ts`    | The process pages, a dry run with the firewall on, a new process saved and walked.                                                                                                                                                                                  |
| `askJooby.spec.ts`     | The platform health review with Ask Jooby off, seeded conversations and their runs.                                                                                                                                                                                 |
| `account.spec.ts`      | Changing a password.                                                                                                                                                                                                                                                |
