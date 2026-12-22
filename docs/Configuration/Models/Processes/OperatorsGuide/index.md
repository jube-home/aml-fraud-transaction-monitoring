---
layout: default
title: Operator's Guide
nav_order: 3
parent: Processes
grand_parent: Models
---

# Operator's Guide

This guide is for the people who run Jube: how to switch the process feature on, what it needs, how to watch it and
what happens when the engine goes away.

## What runs where

Jube does not contain a process engine. It talks over HTTP to **Fluxnova**, a stock engine in its own container, and
performs the work the engine hands out. The quickstart `docker-compose.yml` starts it as the `fluxnova` container
against the Jube database, as the second point below says:

- The engine is bound to `127.0.0.1` on `PROCESS_ENGINE_PORT` (default 8090). Do not publish it beyond the host: Jube
  is its only intended client, and the guard is not a substitute for network isolation.
- In the compose quickstart it keeps its tables in the schema `fluxnova` of the Jube database, created by a migration,
  and connects with the Postgres account Jube uses. On a Jube Cluster `database.sh` provides the account `fluxnova` and
  a schema of the same name that it owns, with no rights between the account and the tables of Jube, as
  the [deployment runbook](../../../../GettingStarted/DeployingWithJubeCluster/DeploymentRunbook/index.html#creating-the-database-users)
  describes. Where an administrator has not created the schema first, the Jube migration creates it and the migration
  account owns it. To keep it apart elsewhere, point `SPRING_DATASOURCE_URL`, `SPRING_DATASOURCE_USERNAME` and
  `SPRING_DATASOURCE_PASSWORD` of the `fluxnova` service at a database and role of its own.
- The image is pinned by digest, and the container is memory-limited (768 MB).

Nothing in this recipe is needed unless processes are enabled.

## Language model steps

A process step that asks the language model directly appears, like an agent step, as an automated Ask Jooby conversation
of the process step kind: on the Ask Jooby conversations page under the agent name `DirectPrompt`, and listed under its
process
instance. A refused prompt, value or reply is listed with the guard rejections. It is bounded by the Ask Jooby settings
for automated work: the daily token or cost budget shared with agent steps, `AskJoobyAutomatedTurnTokenBudget`,
`AskJoobyMaxOutputTokens` and `AskJoobyAgentIdleTimeoutSeconds` as the longest the call may take. With `EnableAskJooby`
off the step raises `agent_unavailable`.

## Settings

| Setting                                     | Default                                | Meaning                                                                                                                                                                                                    |
|---------------------------------------------|----------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| EnableProcess                               | False (True in the compose quickstart) | Switches the feature on. Off means no background job starts and no event is recorded. `docker-compose.yml` starts the engine and sets it to `True`; set `DockerComposeEnableProcess=False` to turn it off. |
| ProcessEngineUrl                            | http://localhost:8090/engine-rest      | The engine's REST address                                                                                                                                                                                  |
| ProcessEngineUser                           | jubesvc                                | The engine account Jube uses                                                                                                                                                                               |
| ProcessEnginePassword                       | null                                   | Its password. Supply it as a secret.                                                                                                                                                                       |
| ProcessEngineTimeoutSeconds                 | 30                                     | Per request timeout                                                                                                                                                                                        |
| ProcessLibraryInstall                       | True                                   | Keep the ready-made processes of provisioned tenants up to date (see *The ready-made processes*)                                                                                                           |
| ProcessWorkerEnabled                        | True                                   | Whether this node performs steps (turn off on nodes that should only host the web app)                                                                                                                     |
| ProcessWorkerBatchSize                      | 10                                     | Tasks fetched per poll                                                                                                                                                                                     |
| ProcessWorkerLockSeconds                    | 120                                    | How long a fetched task is held before the engine offers it again                                                                                                                                          |
| ProcessWorkerMaxConcurrency                 | 8                                      | Steps in progress at once on a node                                                                                                                                                                        |
| ProcessWorkerMaxConcurrencyPerTenant        | 4                                      | The share of those one tenant may use, so one tenant cannot starve the rest                                                                                                                                |
| ProcessManualMaxStartsPerMinute             | 60                                     | The most instances of one process that people or tool steps may start in a minute for a tenant; more are refused until the minute passes                                                                   |
| ProcessManualMaxConcurrentInstances         | 200                                    | The most running instances of one process a tenant may have before a manual or tool start is refused. Case events keep their own limits                                                                    |
| ProcessActivationRuleMaxStartsPerMinute     | 600                                    | The most instances of one process that Activation Rules may start in a minute for a tenant; more are deferred until the minute passes                                                                      |
| ProcessActivationRuleMaxConcurrentInstances | 1000                                   | The most running instances of one process a tenant may have before an Activation Rule start is deferred                                                                                                    |
| ProcessTaskEmail                            | False                                  | Email people when a task is created for them and when it becomes overdue; the default for tenants that do not choose (see *Emailing people about their tasks*)                                             |
| ProcessTaskEmailBaseUrl                     | null                                   | The address people use to reach Jube, so the email can link to the case                                                                                                                                    |
| ProcessTaskEmailLanguage                    | en                                     | The language of the task emails for a tenant that has not chosen one: en, pl, ar, ka, id, sv, ur, hi, fr or es                                                                                             |

At start-up the application runs a **self-test of the guard** and refuses to start the feature if it fails. It also
checks the engine's credentials and version and logs what it finds.

## Permissions

| Permission                   | Id | Grants                                                                             |
|------------------------------|----|------------------------------------------------------------------------------------|
| Author Process Definitions   | 81 | Draw, submit and manage definitions                                                |
| Start Processes              | 82 | Start an instance by hand and see instances                                        |
| Complete Process Tasks       | 83 | See and complete tasks; also shows the Needs your action panel                     |
| Administer Process Incidents | 84 | Retry a failed step, requeue a dead event, and release a task someone else claimed |
| Administer Process Hooks     | 85 | Create, change and pause case events and bindings, and edit the working calendar   |
| View Process Monitoring      | 86 | The status page and emission list                                                  |

## The status page

The pages of this guide are cards of one hub. Choose Administration, then Processes to open it: Process definitions,
Working hours, Process instances, Process status and Process map, each shown only where you hold the permission that
opens it. The address of each page is unchanged.

{% comment %}SHOT id=process-status-page
     route=/administration/processes/status
     steps=none
     frame=page
     state=the Process status page showing the engine as reachable with its version and round-trip time, the load, the backlog by topic and the queue and emission counts
     conveys=one page answers whether the engine is healthy and whether the worker is keeping up
     alt=The Process status page with engine health, load, backlog by topic and queue counts{% endcomment %}

![The Process status page with engine health, load, backlog by topic and queue counts](process-status-page.png)

Administration, then Processes, then Process status shows, on one page and refreshing itself:

- **Engine**: reachable, credentials accepted, version, round-trip time. If the engine is down the page says so in words
  and shows no load.
- **Load**: running instances, those completed in the last day, open incidents.
- **Backlog**: for each topic, tasks waiting and locked and the age of the oldest. If the oldest wait grows, the worker
  is not keeping up or is stopped.
- **Queue**: events waiting, in progress, delivered and dead, and the age of the oldest waiting event.
- **Events handed to processes (emissions)**: counts by outcome and a list of the ones that failed or were skipped.
- **Processes and steps**: for each process, and for each step within it, how many are running, how many finished in the
  last day, how many are overdue, how many have an incident and the average time spent in the step. Each running,
  overdue and incident count opens the search page already filtered to those processes. It is shown to people who also
  hold permission 82.
- **Steps**, **definitions** and **this node's counters**.

{% comment %}SHOT id=process-status-steps
     route=/administration/processes/status
     steps=scroll-to:Processes and steps
     frame=page
     state=the Processes and steps table on the Process status page, each process with its steps indented beneath it and the running, completed in the last day, overdue, incidents and average time in step columns
     conveys=one table shows which process and which step work is piling up in, and each count links to the matching search
     alt=The Processes and steps table with a row per process and an indented row per step showing running, finished, overdue and incident counts{% endcomment %}

![The Processes and steps table with a row per process and an indented row per step showing running, finished, overdue and incident counts](process-status-steps.png)

## Reading a process diagram

Every process diagram, on the instance page, the *Tasks without a case* page and the definitions preview, explains
itself. On the case page the diagram is behind **Show diagram** on an opened process card, and the explanation of each
step is the step list above it, written from the documentation of the process itself; the hover tooltip and the
**Explain a step** list are not shown there. Hover over a step, or choose it from the **Explain a step** list under the
diagram, for a one-line explanation; click a step to pin a details panel under the diagram.

On an instance the panel is where you read what the engine and the step ledger know about one step: **Waiting for** a
role, a person, a timer or a reply and since when, **Done** and how long ago, **Failed** with the incident message, or
**Skipped (cancelled)**; a red **Overdue** badge when the due time has passed; and for an automatic step the number of
attempts and the last outcome from the ledger. A step with no state has not been reached yet. The outlines are green for
done, blue and dashed for where the process is now, and thick red for an open incident.

The instruction shown as **What to do**, and the explanation of a step in the case page's step list, is the
documentation the designer wrote on the step in the BPMN. The library processes document every step, start, end and
failure route, so they explain themselves; a step with no documentation shows only a muted generic sentence. The
one-line wording of an automatic step comes from its topic, for example `jube.approval.approve` reads as "records an
approval"; a topic the product has no sentence for reads as "runs the step" followed by the topic, which tells you the
topic to look for in the step list above.

## Where is it stuck

Start at the **Processes and steps** table on the status page. A step with a growing running count, a high average time
or any overdue or incident count is where work is stopping. Click the count to land on the search page already filtered
to exactly those processes.

{% comment %}SHOT id=process-instances-page
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to running processes with the filter bar, the state chips with counts and the results table
     conveys=every process is searchable by state, step, who it waits on, age, due date and incident, and each row opens its instance
     alt=The Process instances page listing processes with step, waiting on, age, due time and outcome{% endcomment %}

![The Process instances page listing processes with step, waiting on, age, due time and outcome](process-instances-page.png)

Administration, then Processes, then Process instances is the search page (permission 82). The useful questions and how
to ask them:

- **What is stuck on a person or role?** Choose **Waiting on**, then **A role** or **A person** and type the name, or
  sort by **Due**.
- **What is late?** Switch on **Overdue only**.
- **What has failed?** Switch on **With an incident only**, open the row and retry the step (permission 84).
- **What is waiting on nothing?** Choose **Waiting on**, **Nobody**: a running process that waits on no task, timer or
  message is worth a look.
- **What happened to the finished ones?** Choose the **Completed** chip, set **Ended from** and **Ended to**, and read
  the **Outcome** column.
- **Which one is it?** Type the business key (the case id for a process on a case), or the case key such as the account.

**Started from**, **Started to**, **Ended from** and **Ended to** are days in UTC, not in the time zone of the browser:
a chosen day runs from 00:00 UTC to the following 00:00 UTC, so away from UTC the edges of the day sit at the offset
(08:00 to 08:00 in Singapore, 19:00 to 19:00 the day before in New York). Because the filters are in the address, the
same link selects the same processes for everyone.

The state chips carry counts, **Load more** follows the results page by page, and **CSV** or **Excel** exports what is
loaded. The filters are in the address, so a search can be bookmarked or sent to someone.

The search reads a copy of the process state that the task sweep refreshes about every 30 seconds, so the page can trail
the engine by up to about 30 seconds and shows **As of** with the time. A process with no step recorded shows none until
the next sweep has filled it in. Retrying, cancelling and completing always ask the engine, never the copy.

## Where an event went: emissions

Every attempt to hand an event to the process machinery leaves a row in `ProcessEmission`, with the event kept as
JSON. There are three outcomes:

| Outcome          | Meaning                                                                                                  |
|------------------|----------------------------------------------------------------------------------------------------------|
| Recorded         | The event reached the outbox. The row names the outbox entry.                                            |
| Failed to record | The event could not be written to the outbox. The reason is the failure's type name, never message text. |
| Skipped          | The case could not be tied to a tenant (`TenantUnresolved`) or was not found (`CaseNotFound`).           |

The emitter never makes the case operation fail, because a case change must not be lost to a process problem, but it
can no longer lose an event without a trace. To find one: filter the status page's list, call
`POST /api/ProcessMonitoring/Emissions/Search` (with `problems`, `statusId` or `businessKey` in the body), ask the
Process Observer
agent, or search the JSON directly, for example `"EventJson" @> '{"kind":"CaseClosed"}'`. If the database itself is
unavailable the case change fails with it and only a log line remains. Emissions are purged by the retention job once
older than `ProcessRecordRetentionDays` (2190, six years), as described
in [Data Retention and Legal Hold](../../../../Concepts/Retention/index.md).

## Processes started by Activation Rules

An Activation Rule can start a process when it matches
(see [Basic Activation Rules](../../BasicActivationRules/index.md) and
the [Designer's Guide](../DesignersGuide/index.md#starting-a-process-from-an-activation-rule)). It runs with
`EnableProcess` True and never delays the transaction: the engine queues a message, a dispatcher writes the process
event *Activation rule matched* (event kind 17) to the outbox, and the outbox drainer starts the process.

* **The queue.** Where AMQP is on, the message travels on the `jubeProcesses` queue, as notifications and web hooks
  travel on theirs. Where it is off, the
  Process [message queue](../../../../Concepts/Architecture/index.md#message-queues) held in Resp is used. With
  `EnableProcess` not True, nothing is queued and no process is started for a match.
* **Not started.** Shadow rules, suppressed activations and reprocessing never start a process.
  `ActivationRuleIdempotency` is honoured.
* **Business key.** The Entity Analysis Model Instance Entry Guid of the transaction, with no case attached. An instance
  shows *Started via* activation rule.
* **Capacity.** Rule starts are capped for each process of a tenant by `ProcessActivationRuleMaxStartsPerMinute`
  (default 600, counting instances started by Activation Rules in the last minute) and
  `ProcessActivationRuleMaxConcurrentInstances` (default 1000, counting running instances of the process). A value that
  is not a positive whole number uses the default. An event over a cap is not lost and starts nothing: it is deferred
  with the reason `CapacityLimit` and retried after about 30 seconds, until capacity frees. A redelivered event never
  starts a second instance.

Where to look when a match did not start a process:

* **Asynchronous queue balance.** Administration, then Platform, then Performance, Engine, Model asynchronous queue
  balances has a **Process** column, the number of process launches pending in the Process message queue, as sampled by
  each instance. A figure that keeps climbing means the dispatcher is not keeping up.
* **Emissions and the outbox.** The event is recorded like any other, so the status page and
  `POST /api/ProcessMonitoring/Emissions/Search` show it, filtered by the business key. A launch that fails keeps a
  reason code: `DefinitionMissing` (the process is not in the engine), `NotApproved` (it has no approved version),
  `NotPermitted`, `EngineRefused` or `Unexpected`. Failures are retried with back off and then become dead letters.
* **Process instances.** Search the business key, the Guid of the transaction.
* **A start the engine did not answer.** A start that times out, or finds the engine unreachable, may nevertheless have
  reached the engine, so its record is kept without an engine instance and the retry adopts the instance that carries
  its identity, or starts one if there is none. A record that nothing retried within ten minutes is settled by the
  notification sweep, which asks the engine for the instance that carries the record's identity (one query filtered by
  the identity variable, so there is no cap on how many instances of the same process and business key the engine
  holds), adopts it when there is one and otherwise ends the record as cancelled with the note that the engine never
  confirmed the start. The sweep reads the records in pages of 100, in order of their number, and settles up to 1,000 in
  each 30 second cycle; a record it could not settle because the engine could not be asked is left alone, and the next
  cycle carries on after the last record examined, so a run of unsettled records never holds up the ones behind them,
  and when the end is reached the sweep begins again from the first. A node that restarts begins again from the first
  record, which costs nothing because settling a record twice does nothing. A start the engine refuses outright is ended
  as cancelled at once.

## Dead letters and incidents

An event that cannot be delivered is retried with back-off and finally marked **dead**; it stays visible on the status
page and can be **requeued** by someone holding permission 84 once the cause is fixed (for example an unapproved
definition has been approved). A step that fails after its retries becomes an **incident** on the instance page and can
be retried there.

## Decision requests

Where a decision on a case is being driven to a final state by a process, it is held in `CaseDecisionRequest` (search it
by any field of its payload with `"PayloadJson" @> '{...}'`). A request is **pending** until it is applied, rejected,
expired, failed or withdrawn, and then it never changes again. A request left pending because its process is stuck is
found by listing pending requests (API `POST /api/CaseDecisionRequest/Search` with `{"stateId": 1}`, or the Process
Operations agent). Its
requester, or an administrator of process incidents, can withdraw it. Reading requires permission 1 and visibility of
the
case, as for the case itself.

Eight actions can be governed by a process: close, status move, reopen, payment hold release, payment hold refusal, form
submission, macro run and adding a note (the decision request's `KindId` is 1 to 8 in that order). For a bound action
the request is held,
the process runs, and `jube.decision.apply` performs the action only after checking the case has not changed and that
someone other than the requester approved. A request that stops moving is either waiting on a task (see the task list)
or
its instance has an incident (see the instance page). Withdrawing it settles the request and cancels the engine
instance; if the engine cannot be reached when withdrawing, the request is still withdrawn and a warning is logged, and
nothing can apply it afterwards because it is no longer pending.

Each request has a detail view, `GET /api/CaseDecisionRequest/{id}/Detail`, used by the case page: the request, the key
and
version of the process, its diagram, the engine's record of the steps taken, and the people who completed its tasks. It
needs only permission 1 and visibility of the case, so the picture reaches analysts who cannot open the instance pages.
It
is not an Ask Jooby tool. When the engine cannot be asked, the picture is returned without progress.

The detail view also says where the request is waiting and who can approve it: the step, whether it waits for a role or
a person, since when, whether the people who could approve it are known (they are for a role or a person, not for a
timer or a message), how many people other than the requester can approve it, the first ten by name, whether the person
asking is one of them, and whether the requester is the only person who could approve it. A person counts as an approver
when they are active, in the role the step waits for, and hold permission 83 and every permission the process version
requires; a step marked *different person* also leaves out whoever started the process and anyone who completed an
earlier step. The requester is always left out. A request that the requester alone could approve cannot move until it is
withdrawn or another person is given the role.

### Decisions waiting for approval

The Process status page lists every pending request across cases in a grid, for people who can read cases: the case key
(a link), what was asked, the process, the step and who it waits for, who asked, how long it has waited, when it
expires, and flags. The flags are *Only the requester could approve* and *Nobody can approve* (both mean the request is
stuck), *Process stuck* (the instance has an incident) and *Expires soon* (within 24 hours). Rows with a flag come
first, then the oldest. **Open the case** goes to the case; **Withdraw** is offered to the requester and to an
administrator of process incidents, as it is on the case. The list is `GET /api/CaseDecisionRequest/Waiting`, up to 200
pending requests the caller can see, with the same permission and visibility as the other reads; a settled request is
never in it. It is not an Ask Jooby tool.

To see what is waiting: `POST /api/CaseDecisionRequest/Search` with `{"stateId": 1}`, optionally with `caseId` or
`kindId`. The bindings are
listed by `GET /api/ProcessBinding` (each row shows its `decision`).

While a request is pending, claiming a task of the process does not move the case lock: the requester keeps it. A
request
is never applied twice, because settling it is a single transition. A request marked *failed* carries an `ErrorCode`:
`start_failed` (the process would not start), `decision_stale` (the case changed) or the code of the service that
refused
the action when it was applied.

### Expiry and notices

Every 60 seconds, on every node, a sweeper expires pending requests whose `ExpiresDate` has passed (the date is set from
the binding's *Expire a waiting request after* when the request is made). Each expiry is a single transition, so two
nodes
cannot both do it; the engine instance is cancelled, a warning is logged if it cannot be, and the requester gets a
notice.
Requests with no expiry are never touched. The same notice (kind 10, *a decision on a case was settled without being
applied*) is written when a request is rejected, expired or failed, or withdrawn by someone else; the dedupe key is
`decision:<request id>:<state>`, so a redelivered step does not notify twice.

### Completion policies and releasing a held case

A case held by a process shows the refusal "cannot be closed (or leave its status) while a process it started is still
running" with the process names. Each process instance carries a local state: 1 running, 2 completed, 3 terminated by
the
engine, 4 cancelled by a person. The state is refreshed from the engine whenever a policy is checked for a case, not by
a
background job, so a stale "running" row only matters for a case someone is trying to close. If the engine cannot be
asked,
the case stays held.

To release a case, open the instance (Process instances) and use **Cancel this process** with a reason; it needs
permission

84. This marks the instance cancelled in Jube (with who, when and why), asks the engine to cancel it, and logs a warning
    if the engine cannot be reached, in which case the instance may still be alive in the engine though it no longer
    holds the
    case. The instance list and `ProcessInstance` rows keep the cancellation as the audit record.

### Open next steps hold a case

Separately from completion policies, and with no setting to switch it on, a case cannot be closed or moved to another
status while a running process whose business key is the case has an open person task, unclaimed or held, by anyone. It
uses the gate of the case checklist: the same banner, the same override with a reason under permission 71, and the same
audit entry Move blocked, which now names the open steps. Timers, message waits, service steps, suspended or finished
instances and the process doing the closing are not counted. When the engine is not switched on, the gate does nothing
and costs nothing. When it is switched on, has a running instance for the case and cannot be asked, the move is refused
with a 503 and the case stays as it was; it clears by itself when the engine returns, and a person with permission 84
can cancel the instance to release the case sooner.

## The ready-made processes

The ready-made processes ship as global default process templates (`decision-review`,
`decision-two-reviews`, `approval-review`, `escalate-on-breach`, `request-information`, `triage-new-case`,
`platform-health-review`, the
`review_routing` decision table and the seventeen processes of the [Scenarios](../Scenarios/index.md)), twenty five in
all. Nothing installs them into a tenant at start-up. The demonstration tenant is given them when the database is built,
as approved version 1 with the approver recorded as `Administrator`; any other tenant is given them by the provision
action of the default content (permission 94, *Provision Default Processes*), which copies the templates in once, and by
the reset action later. A tenant that has been provisioned cannot be provisioned again; it resets instead.

A reset brings a default process back to what the platform ships without losing work:

- A process nobody changed is brought up to date: the shipped version becomes a new approved version and the old one is
  superseded, so instances already running keep the version they started on.
- A process a person edited, suspended or retired is kept exactly where it is and reported as kept. It is not renamed,
  because other processes and bindings call a process by its key.
- A process whose key a tenant created for itself, which the platform did not install, is never touched and is reported
  as skipped.
- A process that was deleted is brought back.
- Nothing is ever physically deleted.

With `EnableProcess` and `ProcessLibraryInstall` on, the catalogue reconciler also keeps the processes of a provisioned
tenant that nobody edited up to date with the templates, and adds in the demonstration workflow a
set of bindings (close, reopen, hold release and hold refusal to `decision-review`) and two **disabled** case events
(*Escalate on checklist breach*, *Triage new cases*) and a message case event (*Information received*) once, and the
demonstration model gets an approval binding to `approval-review`. Of these only the close binding and the demonstration
model approval binding are installed **switched on**, so that a prepared demonstration case can be closed and reviewed
without any setup; reopen, hold release, hold refusal and the two starting case events are installed **disabled**, and
the *Information received* case event is installed **enabled** because it only delivers a reply to a process that is
already waiting for it. A tenant that has not been provisioned is left alone. Set `ProcessLibraryInstall` to False to
stop the reconciler;
processes already installed stay. The review task is offered to the role named `Administrator`, so in tenants without
such a
role clone the process and change the candidate group.

## The task notifier

Every 30 seconds, on every node, a sweeper looks at each tenant that has processes. For each role that may complete
tasks
it asks the engine for the tasks waiting for that role and writes one bell notification per person in the role, for each
task, if the role is allowed to start the process the task belongs to. It never writes the same notification twice (the
notice is keyed by the task, so several nodes sweeping at once is harmless), and it resolves a notice when the task is
completed, or when someone else claims it. If the engine is unreachable the sweep for that tenant is skipped and tried
again. There is nothing to configure; it runs whenever `EnableProcess` is on.

### Live updates to open pages

The case page, the Cases and Models waiting panels and the Process pages do not poll every few seconds. They listen to
the change stream that every page already holds open (`/api/ServiceChange/Stream`), and the engine side announces to it
whenever process state moves without a person doing it. The announcements are made, for the organisation concerned only,
by the step worker after each step it finishes, when a process is started (by a person, a case event, a decision request
or a demonstration), when a case event delivers a message to a waiting process, by the task sweep when a task appears or
is resolved and when an instance moves, ends or becomes overdue (which covers timers), when a held claim is released for
being idle, and when a decision request is expired by the sweeper or sent for review. They name the areas `ProcessTask`,
`ProcessInstance`, `ProcessSearch` and `CaseDecisionRequest`, with the case as the entity where one is known, and carry
no data: an open page that has the area on screen fetches it again under its own permissions. Claiming, releasing,
reassigning and completing a task by a person announce the same way.

A burst is coalesced for each organisation and area: the first announcement in a one second window goes out at once and
everything else in the window is sent as a single one when it closes, naming no case when it covers several. Pages also
fetch again when the stream reconnects and when the window regains focus, and a stream that the server or a proxy ended
with an error, such as a 502 or 503 while the server restarts, is opened again by the page after a pause and not left
closed until the page is reloaded, and keep a once-a-minute check as a safety net, so a lost announcement is never worse
than a minute behind. On a single node the announcements stay in the process; with Garnet or Resp they reach every node.

### Overdue tasks, idle claims and approvals

The same sweeper notices tasks past their due time (`jube.due`, or `jube.dueBusiness` when the step counts working
hours) once each (bell notice kind 11, event 16) and resolves the notice
when the task is done. `ProcessTaskIdleReleaseMinutes` (default 0, off) releases a claim idle for that many minutes and
gives
the case lock back. Reassigning a task needs permission 84, and handing the case lock to the new person, as the
supervisor's Reassign does, needs permission 18 as well; without it the task is reassigned and the case lock stays as it
was. The approval of a model's changes by a process uses permission 44
for each reviewer and 85 to attach the binding; a change is sent to its process with
`POST /api/EntityApprovalProcess/Start`,
which answers 409 when no approval process is switched on or the version is no longer current.

### Working hours

Teams usually measure turnaround in working hours, so a step can be due after working time instead of wall clock time
(the
Designer's guide shows how: the **Count working hours only** switch beside **Due after**, or the `jube.dueBusiness`
property). Each tenant has one working calendar, edited under **Administration**, **Processes**, **Working hours**,
which
needs permission 85, *Administer Process Hooks*, the permission that already governs the rest of the process settings.

{% comment %}SHOT id=administration-working-hours
     route=/administration/working-hours
     steps=none
     frame=page
     state=the Working hours page of Administration, Processes, with the time zone of the tenant calendar and, for each weekday, its working periods, with Add a period and Remove, and Saturday and Sunday as not working days
     conveys=a tenant has one working calendar of a time zone, working periods for each weekday and holidays, and the page says when it is still the default
     alt=The Working hours page with the time zone UTC and a row for each weekday with its start and end times, Monday to Friday 09:00 to 17:00, and Saturday and Sunday as not working days{% endcomment %}

![The Working hours page with the time zone UTC and a row for each weekday with its start and end times, Monday to Friday 09:00 to 17:00, and Saturday and Sunday as not working days](administration-working-hours.png)

### The default working calendar

A tenant starts with a working calendar of Monday to Friday, 09:00 to 17:00, in the UTC time zone. The **Provision
default working calendar** button on the Working hours page, shown to a holder of permission 96, adopts the calendar the
tenant already has without changing it, or creates the standard one where there is none. Once provisioned, the button
becomes **Reset default working calendar**, which puts the working hours back to the standard week and keeps the time
zone and the holidays as they are.

The calendar holds:

- a **time zone**, an IANA name such as `Europe/London`. The start and end times and the holidays are read in this zone,
  so
  daylight saving changes move the opening time in UTC but not in local time;
- **working periods** for each weekday, each a start and an end as `HH:mm` (`24:00` is midnight). A weekday with no
  period is
  not a working day, and a weekday may have several periods, such as a morning and an afternoon either side of a break;
- **holidays**, whole local dates with a name, on which nobody works whatever the weekday.

A tenant that has never saved a calendar uses Monday to Friday 09:00 to 17:00 UTC with no holidays, so working hours due
times work from the first day; the page says so while that is the case. Saving replaces the whole calendar, and at least
one
working period is required. The calendar is read when the due time is worked out, which the sweeper does about every
thirty
seconds for the tasks it shows, so a change reaches the due time of tasks already waiting within a minute or so, and
tasks
created afterwards use it from the start. A task created outside working hours starts counting at the next opening.

The ready-made *Escalate on breach* process counts its four hours as working hours. The library change is picked up by
the
catalogue reconciler like any other, so existing tenants receive the new version without action.

A timer in a process (a wait step or a timer boundary) always counts wall clock time. Only user task due times count
working hours.

The demonstration tenant's calendar carries five holidays: Christmas Day and Boxing Day 2026, New Year's Day 2027, and
Good Friday and Easter Monday 2027. They are real dates and are not moved with the day of installation, so a working
hours due time that spans one of them is later by that day, which is the behaviour to look for.

### Emailing people about their tasks

By default people learn about a task only from the bell and the *Needs your action* panel. With `ProcessTaskEmail` set
to
`True` the same sweeper also emails people, through the SMTP settings that the other email features use, in two cases:

- **A task is created** for a person or for a role. The email goes to the person, or to each member of the role who may
  complete it. A task given directly to one person, with no role offered it, is emailed to that person alone, and says
  *You must now do this*, with the step's instruction, the process name, the case number, the due time
  and a link. Only tasks created in the last 24 hours are announced, so switching the setting on does not flood people
  with
  old work.
- **A task becomes overdue.** The email goes to the same people once and says that it is overdue and must be done now. A
  task
  past its due time when the setting is switched on is still chased once.

People with no email address are skipped. Each email is recorded in the `ProcessTaskEmail` table before it is sent, once
for
each task, person and reason, so a restart or several nodes sweeping together never send the same email twice. If the
mail
server refuses an email, it is recorded as failed and is not retried. The email carries the case number only, never case
values. Set `ProcessTaskEmailBaseUrl` (for example `https://jube.example.com`) so the email links to the case or to
*Tasks without a case*; without it the email asks the person to sign in. `ProcessTaskEmail` is the installation setting,
and
it is the default for every tenant. A landlord can override it for one tenant on the Tenants page, in the Notifications
group: *Use the installation setting*, *Email people about their tasks* or *Never email about tasks*.

The email is written in the language of the tenant, one of English, Polish, Arabic, Georgian, Indonesian, Swedish, Urdu,
Hindi, French or Spanish, chosen in the same group. With *Use the installation setting* the language is the
`ProcessTaskEmailLanguage`
Environment Variable, `en` unless set. The language is that of the tenant rather than of the person because the language
a
person reads the screen in is chosen in their browser and is not stored against them. The task name, the instruction and
the
process name are shown as they were written. Arabic and Urdu emails are laid out right to left.

## Erasing a data subject

Erasure and subject access, described under [Data Retention and Legal Hold](../../../../Concepts/Retention/index.html),
reaches the data that processes hold about a subject, with the limits stated here.

| Data                                                                               | Held in                                                   | Personal data                                      | Erased                                                                                                         | In the access export |
|------------------------------------------------------------------------------------|-----------------------------------------------------------|----------------------------------------------------|----------------------------------------------------------------------------------------------------------------|----------------------|
| Process variables, tasks, assignees, comments, activity and history                | The process engine, schema `fluxnova`                     | Yes: case ids, reasons, form values, agent answers | Yes, by the engine's REST interface: cancel, then delete the history, for each instance on the subject's cases | No                   |
| The instance row: business key, state, outcome, started by                         | ProcessInstance                                           | The case id and staff names                        | Kept, as the record that a process ran                                                                         | No                   |
| The note on an ended instance                                                      | ProcessInstance.EndedNote                                 | Can be                                             | Cleared                                                                                                        | No                   |
| Step results and messages, including agent answers                                 | ProcessStepLedger                                         | Yes                                                | Cleared                                                                                                        | No                   |
| Event variables, which include the case key value                                  | ProcessOutbox                                             | Yes                                                | Cleared; an undelivered row is made Dead                                                                       | No                   |
| Emitted events                                                                     | ProcessEmission                                           | Yes                                                | Replaced with an empty object                                                                                  | No                   |
| Decision request payload, fingerprint and reason                                   | CaseDecisionRequest                                       | Yes                                                | Cleared                                                                                                        | No                   |
| The inputs and outputs of each decision table evaluation                           | ProcessDecisionLog; the engine keeps none                 | Yes: case values                                   | Deleted for the subject's cases or key value                                                                   | No                   |
| Agent step conversations: title, messages, runs, tool calls, memories, cached data | The Ask Jooby tables                                      | Yes                                                | No: retained for regulatory compliance                                                                         | No                   |
| Who completed, claimed or was emailed about a task                                 | ProcessTaskCompletion, ProcessTaskClaim, ProcessTaskEmail | Staff only                                         | Kept                                                                                                           | No                   |
| Process definitions, versions, case events, bindings, offers, working calendar     | Their own tables                                          | No                                                 | Not applicable                                                                                                 | No                   |
| Form entries filed by tasks and start forms                                        | CaseWorkflowFormEntry and its values                      | Yes, as case records                               | Not erased, like all case forms                                                                                | No                   |

Two things need an operator's care. First, the process engine must be reachable when an erasure runs; if it is not, the
request waits as Approved and the log says why. Second, the database role that performs erasures, `jube_purge` in a
cluster, needs the grants in `Jube.Cluster/database.sh`; a database built before the process erasure existed needs the
script run again, or the erasure fails with a permission error and is retried on the next pass.

## The decision log

A decision task in a process, or a decision table evaluated for a case on its own, passes case values into the engine
and takes an answer out. The engine would keep that evaluation in its own history, with no business key, so a subject's
erasure could not find it. Jube therefore keeps the record itself, in the ProcessDecisionLog table, and deletes the
engine's copy straight after.

- Every evaluation becomes one row: the tenant, the case id and key value, the process instance and the step, the
  decision key and its version, the inputs, the outputs, the rules that matched, the user the process ran as and when it
  was evaluated. A background pass reads the engine's decision history every five seconds, writes the rows, and then
  asks the engine, through its REST interface, to delete each evaluation it has recorded. An evaluation made outside a
  process goes through one path in Jube, which writes the row and deletes the engine's copy before it returns.
- The engine deletes history as a batch that it runs a moment after it accepts the request, so an evaluation can still
  be listed for a few seconds after Jube has asked. Jube treats a request the engine accepted as done and asks again
  only if the evaluation is still there ten minutes later.
- A deletion the engine refuses or cannot answer is retried with a growing delay, up to eight attempts. The row keeps
  the reason as a short code and never the engine's error text. While any engine copy is outstanding the **Process
  status** page shows a warning with the count and how many have used every attempt; those need an operator, because the
  engine copy still holds case values. The log carries an error line for each one that gives up.
- An evaluation in the engine that no process of Jube owns, and that is more than two minutes old, is deleted without a
  row, because it cannot be tied to a case.
- Rows are never physically deleted by the application, which holds no delete grant on the table; a row is logically
  deleted and every query leaves such rows out. Only an erasure, running as the purge role, removes rows, those of the
  subject's cases or carrying the subject's key value. The table is runtime data and Preservation does not carry it.
- Analysts read the log on the case page, under the Processes card, and on the page of a process instance. It shows only
  the cases the reader's roles can see, and needs the same permission as the Cases page.

## The catalogue reconciler

Jube's catalogue, not the engine, is the source of truth for which definitions are approved. Twenty seconds after start
and every two minutes afterwards, on every node, a reconciler walks every approved definition of every tenant:

1. It runs the **guard again** over the stored document. If the document no longer passes (the guard has been made
   stricter, or the stored text no longer matches its recorded hash), the version becomes **Suspended**, the reason is
   written on the version, the engine's copy is suspended, and Jube refuses to start it from then on. The log names the
   definition and the reason. A suspended version needs a corrected upload and a fresh approval by a second person. The
   exception is a process Jube itself installed: when the version Jube installed is the one the catalogue suspended for
   these reasons, the next start of Jube installs the library's current document as a new approved version, and the
   suspended one stays as history. A version a person suspended, or one a person submitted, is never replaced.
2. If the engine does not hold the approved version (a wiped or rebuilt engine database), it is **redeployed** from the
   stored document and the new deployment is recorded on the version.
3. If the engine cannot be reached, nothing changes and the pass is repeated later.

A rebuilt engine therefore needs no manual redeployment; allow up to two minutes (or restart a node) for it to catch up.

## Moving processes between environments

Process configuration is promoted from a lower environment to a higher one
by [Preservation](../../../Preservation/index.md), in the same single package and the same single transaction as the
models and case workflows the processes act on. The package always carries the process definitions with every version
(including the approval history written on each version: who submitted it, who decided it, when, and the reason a
version was rejected), the processes offered for each case status or workflow, the process bindings, the case events and
the tenant's working calendar. It never carries instances, the step ledger, the outbox, emissions, task claims and
completions, task emails or decision requests: those are the running state of one environment and refer to its own cases
and to engine task ids that exist nowhere else.

On import:

1. **Every document is run through the guard again**, in the target environment, before anything is touched. A draft,
   pending or approved version that the guard refuses, or whose recorded key or hash does not match its document,
   refuses the package as a whole and no safety snapshot is taken. The answer names the definition key and the guard
   finding code and nothing more, for example *The package was refused because process definition pres-review failed
   validation (ElementNotAllowed). Nothing was changed.*, in the language of the person importing, and the refusal is
   written to the audit log and to the import record with the same reason. The preview of the import shows the same
   thing beforehand as a blocker. A package with two approved versions of one definition, an unknown status or a bad
   working calendar is refused as an unreadable package, without naming a definition. The topics, called keys and
   decision keys of each version are recomputed from the document rather than trusted from the file.
    - **Skip definitions that fail validation** is a box on the import step, off by default and needing no permission
      beyond that of import. Ticked, a definition that fails is excluded entirely, with all its versions (it is never
      imported, not even as a draft), the bindings, offers and case events that name it are dropped, and everything else
      is imported. The definitions skipped are listed in the result under *Process definitions skipped because they
      failed validation*, with the finding codes, and in the audit log. A restore of a snapshot has no such box: a
      snapshot the guard now refuses is refused with the same named reason, rather than as an unexpected error.
2. **An approved version arrives approved, and undeployed.** Its approval history is kept verbatim, but the deployment
   recorded on it in the source environment means nothing here, so the deployment id, the engine definition id and the
   deployed date are cleared. The immediate pass of the catalogue reconciler described above, or at the latest the next
   scheduled one, deploys it to this environment's engine. If the engine cannot be reached the version stays approved
   and is deployed when it can be.
3. **The target's process configuration is cleared first, then the package is inserted.** The import is a merge in
   effect, but the first step inside the transaction is the logical clearing of the tenant's process configuration: its
   bindings, offers, case events and working calendar are marked deleted, and so is every definition version that no
   instance refers to, together with a definition left with no version. Marking is all the application can do, because
   its database login has no DELETE right: the rows stay in their tables with Deleted set, the user and time, and the id
   of the import that cleared them, and no screen, tool or process reads them. The clearing is restorable, by the safety
   snapshot taken before the transaction and by the transaction rolling back with everything else if any later step
   fails. A version that a process instance refers to is marked deleted and kept, never physically removed, and its
   definition stays, so history keeps resolving. The package is then inserted: a definition (by kind and key) that
   stayed keeps its row, and each version is matched by the hash of its document, a match taking the lifecycle (status,
   submission, decision, reason) from the package and any other version being added with its own number or, if that
   number is taken, the next one. Where the package approves a version, any other approved version of that definition
   becomes Superseded; where it approves none, it becomes Retired.
4. **Bindings, offers and case events are replaced.** The target's own are marked deleted and the package's inserted
   with new guids. Each of them names a case entity by guid (a model, a workflow, a status, a form, a macro or an
   action) and a case event may name a case workflow by id; every one of those references is remapped to the entity of
   the same identity that the same import created. A binding, offer or case event whose entity is not in the package is
   dropped, as is a case event whose binding was dropped, because its reference would otherwise point at something
   unrelated in the target.
5. **The working calendar is replaced**, after its time zone and periods are validated.

A package made before processes were carried has no process section. Importing it leaves the target's process
configuration exactly as it was. A package made now by an environment that has no processes carries an empty section,
and importing it empties the target's, as the rest of the configuration is replaced by an import.

The run-as user named on an approved version is a user of the source environment. Users are never carried, so create a
user of that name in the target (or submit a new version naming one that exists) before the process starts a service
task; until then an instance of the process fails at its first step. The preview of the import warns of this beforehand,
naming the users who do not exist in the tenant, so it can be done before the import is confirmed.

## When the engine is down

When Jube starts, the process background jobs wait until the engine answers before their first cycle, asking every two
seconds and logging a warning about every ten. The rest of Jube, including transaction processing, starts without
waiting.

| What                                                 | Behaviour                                                                                                                                                                                   |
|------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Case operations                                      | Unaffected. Events are written to the outbox in Jube's own database.                                                                                                                        |
| Events                                               | Queue in the outbox and are delivered when the engine returns. The status page shows depth and oldest age.                                                                                  |
| Tasks                                                | The list and completion return a clear error until the engine returns. Nothing is lost.                                                                                                     |
| A case held by a running process (completion policy) | Closing or leaving the status stays refused while the engine cannot be asked. Cancel the instance (permission 84) to release the case.                                                      |
| An action whose decision is bound to a process       | Refused. Nothing changes and the analyst is told the review process is unavailable. The action is never made without its review. Remove the binding to do it without a process.             |
| A case with an open next step                        | Closing or moving the case is refused with a 503 while the engine cannot say whether a next step is open, but only for a case that has a running process. Cases without one are unaffected. |
| Starting a process by hand                           | Fails at once with an engine error. It is an explicit action, so it is not queued.                                                                                                          |
| Steps already running                                | Redelivered when the engine returns; the ledger prevents a repeated side effect.                                                                                                            |

## Known limits

- A request is held for a person's own action. Actions the system takes on its own, without a person asking, are not
  held.
- Each person asking for the same kind of action on the same case sees the first request, not a second one.
- Case events have no second-person approval.
- A note held for review cannot carry attachments; attach them once the note exists.

- Per-topic concurrency caps do not exist; only a global and a per-tenant cap do.
- Preservation never carries the run-as user, because users are never carried; the preview of an import warns that the
  run-as user of an approved version is missing in the target, and the import still goes ahead.
