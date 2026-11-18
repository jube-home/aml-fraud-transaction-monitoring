---
layout: default
title: Operator's Guide
nav_order: 3
parent: Processes
---

# Operator's Guide

This guide is for the people who run Jube: how to switch the process feature on, what it needs, how to watch it and
what happens when the engine goes away.

## What runs where

Jube does not contain a process engine. It talks over HTTP to **Fluxnova**, a stock engine in its own container with its
own Postgres database, and performs the work the engine hands out. The recipe is `docker-compose.process.yml`:

- The engine is bound to `127.0.0.1` on `PROCESS_ENGINE_PORT` (default 8090). Do not publish it beyond the host: Jube
  is its only intended client, and the guard is not a substitute for network isolation.
- In the compose quickstart it keeps its tables in the schema `jubeprocess` of the Jube database, created by a migration, and connects with the Postgres account Jube uses. To keep it apart, point `SPRING_DATASOURCE_URL`, `SPRING_DATASOURCE_USERNAME` and `SPRING_DATASOURCE_PASSWORD` of the `fluxnova` service at a database and role of its own.
- The image is pinned by digest, and the container is memory-limited (768 MB).

Nothing in this recipe is needed unless processes are enabled.

## Settings

| Setting                              | Default                            | Meaning                                                                                     |
|--------------------------------------|------------------------------------|---------------------------------------------------------------------------------------------|
| EnableProcess                        | False (True in the compose quickstart) | Switches the feature on. Off means no hosted service starts and no event is recorded. `docker-compose.yml` starts the engine and sets it to `True`; set `DockerComposeEnableProcess=False` to turn it off. |
| ProcessEngineUrl                     | http://localhost:8090/engine-rest  | The engine's REST address                                                                   |
| ProcessEngineUser                    | jubesvc                            | The engine account Jube uses                                                                |
| ProcessEnginePassword                | null                               | Its password. Supply it as a secret.                                                        |
| ProcessEngineTimeoutSeconds          | 30                                 | Per request timeout                                                                         |
| ProcessLibraryInstall                | True                               | Install the ready-made processes into every tenant (see *The ready-made processes*)         |
| ProcessWorkerEnabled                 | True                               | Whether this node performs steps (turn off on nodes that should only host the web app)      |
| ProcessWorkerBatchSize               | 10                                 | Tasks fetched per poll                                                                      |
| ProcessWorkerLockSeconds             | 120                                | How long a fetched task is held before the engine offers it again                           |
| ProcessWorkerMaxConcurrency          | 8                                  | Steps in progress at once on a node                                                         |
| ProcessWorkerMaxConcurrencyPerTenant | 4                                  | The share of those one tenant may use, so one tenant cannot starve the rest                 |

At start-up the application runs a **self-test of the guard** and refuses to start the feature if it fails. It also
checks the engine's credentials and version and logs what it finds.

## Permissions

| Permission                      | Id | Grants                                                         |
|---------------------------------|----|----------------------------------------------------------------|
| Author Process Definitions      | 81 | Draw, submit and manage definitions                            |
| Start Processes                 | 82 | Start an instance by hand and see instances                    |
| Complete Process Tasks          | 83 | See and complete tasks; also shows the My tasks menu item      |
| Administer Process Incidents    | 84 | Retry a failed step, requeue a dead event, and release a task someone else claimed |
| Administer Process Hooks        | 85 | Create, change and pause hooks                                 |
| View Process Monitoring         | 86 | The status page and emission list                              |

## The status page

{% comment %}SHOT id=process-status-page
     route=/administration/processes/status
     steps=none
     frame=page
     state=the Process status page showing the engine as reachable with its version and round-trip time, the load, the backlog by topic and the queue and emission counts
     conveys=one page answers whether the engine is healthy and whether the worker is keeping up
     alt=The Process status page with engine health, load, backlog by topic and queue counts{% endcomment %}

![The Process status page with engine health, load, backlog by topic and queue counts](process-status-page.png)

Administration, Processes, Status shows, on one page and refreshing itself:

- **Engine**: reachable, credentials accepted, version, round-trip time. If the engine is down the page says so in words and shows no load.
- **Load**: running instances, those completed in the last day, open incidents.
- **Backlog**: for each topic, tasks waiting and locked and the age of the oldest. If the oldest wait grows, the worker is not keeping up or is stopped.
- **Queue**: events waiting, in progress, delivered and dead, and the age of the oldest waiting event.
- **Events handed to processes (emissions)**: counts by outcome and a list of the ones that failed or were skipped.
- **Steps**, **definitions** and **this node's counters**.

{% comment %}SHOT id=process-instances-page
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page listing running and completed instances with their process, business key, state and start time
     conveys=every process instance is listed with its state and can be opened to see its diagram and incidents
     alt=The Process instances page listing instances with process, business key, state and start time{% endcomment %}

![The Process instances page listing instances with process, business key, state and start time](process-instances-page.png)

## Where an event went: emissions

Every attempt to hand an event to the process machinery leaves a row in `ProcessEmission`, with the event kept as
JSON. There are three outcomes:

| Outcome            | Meaning                                                                                                                   |
|--------------------|---------------------------------------------------------------------------------------------------------------------------|
| Recorded           | The event reached the outbox. The row names the outbox entry.                                                             |
| Failed to record   | The event could not be written to the outbox. The reason is the failure's type name, never message text.                  |
| Skipped            | The case could not be tied to a tenant (`TenantUnresolved`) or was not found (`CaseNotFound`).                            |

The emitter never makes the case operation fail, because a case change must not be lost to a process problem, but it
can no longer lose an event without a trace. To find one: filter the status page's list, call
`GET /api/ProcessMonitoring/Emissions` (with `problems=true`, `status=` or `businessKey=`), ask the Process Observer
agent, or search the JSON directly, for example `"EventJson" @> '{"kind":"CaseClosed"}'`. If the database itself is
unavailable the case change fails with it and only a log line remains. There is no purge yet.

## Dead letters and incidents

An event that cannot be delivered is retried with back-off and finally marked **dead**; it stays visible on the status
page and can be **requeued** by someone holding permission 84 once the cause is fixed (for example an unapproved
definition has been approved). A step that fails after its retries becomes an **incident** on the instance page and can
be retried there.

## Decision requests

Where a decision on a case is being driven to a final state by a process, it is held in `CaseDecisionRequest` (search it
by any field of its payload with `"PayloadJson" @> '{...}'`). A request is **pending** until it is applied, rejected,
expired, failed or withdrawn, and then it never changes again. A request left pending because its process is stuck is
found by listing pending requests (API `GET /api/CaseDecisionRequest?state=1`, or the Process Operations agent). Its
requester, or an administrator of process incidents, can withdraw it. Reading requires permission 1 and visibility of the
case, as for the case itself.

Eight actions can be governed by a process: close, status move, reopen, payment hold release, payment hold refusal, form
submission, macro run and adding a note (the decision request's `KindId` is 1 to 8 in that order). For a bound action the request is held,
the process runs, and `jube.decision.apply` performs the action only after checking the case has not changed and that
someone other than the requester approved. A request that stops moving is either waiting on a task (see the task list) or
its instance has an incident (see the instance page). Withdrawing it settles the request and cancels the engine
instance; if the engine cannot be reached when withdrawing, the request is still withdrawn and a warning is logged, and
nothing can apply it afterwards because it is no longer pending.

Each request has a detail view, `GET /api/CaseDecisionRequest/{id}/Detail`, used by the case page: the request, the key and
version of the process, its diagram, the engine's record of the steps taken, and the people who completed its tasks. It
needs only permission 1 and visibility of the case, so the picture reaches analysts who cannot open the instance pages. It
is not an Ask Jooby tool. When the engine cannot be asked, the picture is returned without progress.

To see what is waiting: `GET /api/CaseDecisionRequest?state=1`, optionally with `caseId` or `kind`. The bindings are
listed by `GET /api/ProcessBinding` (each row shows its `decision`).

While a request is pending, claiming a task of the process does not move the case lock: the requester keeps it. A request
is never applied twice, because settling it is a single transition. A request marked *failed* carries an `ErrorCode`:
`start_failed` (the process would not start), `decision_stale` (the case changed) or the code of the service that refused
the action when it was applied.

### Expiry and notices

Every 60 seconds, on every node, a sweeper expires pending requests whose `ExpiresDate` has passed (the date is set from
the binding's *Expire a request after (hours)* when the request is made). Each expiry is a single transition, so two nodes
cannot both do it; the engine instance is cancelled, a warning is logged if it cannot be, and the requester gets a notice.
Requests with no expiry are never touched. The same notice (kind 10, *a decision on a case was settled without being
applied*) is written when a request is rejected, expired or failed, or withdrawn by someone else; the dedupe key is
`decision:<request id>:<state>`, so a redelivered step does not notify twice.

### Completion policies and releasing a held case

A case held by a process shows the refusal "cannot be closed (or leave its status) while a process it started is still
running" with the process names. Each process instance carries a local state: 1 running, 2 completed, 3 terminated by the
engine, 4 cancelled by a person. The state is refreshed from the engine whenever a policy is checked for a case, not by a
background job, so a stale "running" row only matters for a case someone is trying to close. If the engine cannot be asked,
the case stays held.

To release a case, open the instance (Process instances) and use **Cancel this process** with a reason; it needs permission
84. This marks the instance cancelled in Jube (with who, when and why), asks the engine to cancel it, and logs a warning
if the engine cannot be reached, in which case the instance may still be alive in the engine though it no longer holds the
case. The instance list and `ProcessInstance` rows keep the cancellation as the audit record.

## The ready-made processes

With `EnableProcess` and `ProcessLibraryInstall` on, the catalogue reconciler installs the library (`decision-review`,
`decision-two-reviews`, `approval-review`, `escalate-on-breach`, `request-information`, `triage-new-case` and the
`review_routing` decision table) into every tenant, the default Administrator tenant included, before each pass, as an approved version 1 with the approver recorded as
`Administrator`. It is idempotent: an existing key is skipped, so it never overwrites a tenant's edited or replaced process.
A library process that the current guard refuses is logged at error level and skipped. In the demonstration workflow a
set of bindings (close, reopen, hold release and hold refusal to `decision-review`) and two **disabled** hooks
(*Escalate on checklist breach*, *Triage new cases*) and a message hook (*Information received*) are added once, and the demonstration model gets an approval binding to `approval-review`. Of these only the close binding and the demonstration model approval binding are installed **switched on**, so that a prepared demonstration case can be closed and reviewed without any setup; reopen, hold release, hold refusal and the two start hooks are installed **disabled**, and the *Information received* hook is installed **enabled** because it only delivers a reply to a process that is already waiting for it. Set `ProcessLibraryInstall` to False to stop installing;
processes already installed stay. The review task is offered to the role named `Administrator`, so in tenants without such a
role clone the process and change the candidate group.

### Database changes that arrive with this feature

Migrations `2026111717` to `2026111728` (process tables, emission tracking, bindings, decision requests, decision kinds,
completion policy and expiry, required approvers, the outside-approval overlay and task claims) are additive: new tables, and new columns with defaults on `ProcessHook`, `ProcessBinding`,
`ProcessInstance` and `CaseDecisionRequest`. They were checked against the other seeding migrations on two scratch
databases: a fresh database takes every migration in one run, and a database that had already run the seeding migrations
(version numbers `2026111790` to `2026111794`) takes these afterwards without complaint, although these have the lower
version numbers.

## The task notifier

Every 30 seconds, on every node, a sweeper looks at each tenant that has processes. For each role that may complete tasks
it asks the engine for the tasks waiting for that role and writes one bell notification per person in the role, for each
task, if the role is allowed to start the process the task belongs to. It never writes the same notification twice (the
notice is keyed by the task, so several nodes sweeping at once is harmless), and it resolves a notice when the task is
completed, or when someone else claims it. If the engine is unreachable the sweep for that tenant is skipped and tried
again. There is nothing to configure; it runs whenever `EnableProcess` is on.

### Overdue tasks, idle claims and approvals

The same sweeper notices tasks past their `jube.due` time once each (bell notice kind 11, event 16) and resolves the notice
when the task is done. `ProcessTaskIdleReleaseMinutes` (default 0, off) releases a claim idle for that many minutes and gives
the case lock back. Reassigning a task needs permission 84. The approval of a model's changes by a process uses permission 44
for each reviewer and 85 to attach the binding; a change is sent to its process with `POST /api/EntityApprovalProcess/Start`,
which answers 409 when no approval process is switched on or the version is no longer current.

## The catalogue reconciler

Jube's catalogue, not the engine, is the source of truth for which definitions are approved. Twenty seconds after start
and every ten minutes afterwards, on every node, a reconciler walks every approved definition of every tenant:

1. It runs the **guard again** over the stored document. If the document no longer passes (the guard has been made
   stricter, or the stored text no longer matches its recorded hash), the version becomes **Suspended**, the reason is
   written on the version, the engine's copy is suspended, and Jube refuses to start it from then on. The log names the
   definition and the reason. A suspended version needs a corrected upload and a fresh approval by a second person.
2. If the engine does not hold the approved version (a wiped or rebuilt engine database), it is **redeployed** from the
   stored document and the new deployment is recorded on the version.
3. If the engine cannot be reached, nothing changes and the pass is repeated later.

A rebuilt engine therefore needs no manual redeployment; allow up to ten minutes (or restart a node) for it to catch up.

## When the engine is down

| What                         | Behaviour                                                                                                         |
|------------------------------|-------------------------------------------------------------------------------------------------------------------|
| Case operations              | Unaffected. Events are written to the outbox in Jube's own database.                                              |
| Events                       | Queue in the outbox and are delivered when the engine returns. The status page shows depth and oldest age.        |
| Tasks                        | The list and completion return a clear error until the engine returns. Nothing is lost.                           |
| A case held by a running process (completion policy) | Closing or leaving the status stays refused while the engine cannot be asked. Cancel the instance (permission 84) to release the case. |
| An action whose decision is bound to a process | Refused. Nothing changes and the analyst is told the review process is unavailable. The action is never made without its review. Remove the binding to do it without a process. |
| Starting a process by hand   | Fails at once with an engine error. It is an explicit action, so it is not queued.                                |
| Steps already running        | Redelivered when the engine returns; the ledger prevents a repeated side effect.                                  |

## Known limits

- A request is held for a person's own action. Actions the system takes on its own, without a person asking, are not held.
- Each person asking for the same kind of action on the same case sees the first request, not a second one.

- Per-topic concurrency caps do not exist; only a global and a per-tenant cap do.
- CI runs the engine contract tests only when an engine is available; without one they are skipped.
