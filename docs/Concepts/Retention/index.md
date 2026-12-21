---
layout: default
title: Data Retention and Legal Hold
nav_order: 7
parent: Security and Governance
grand_parent: Concepts
---

# Data Retention and Legal Hold

By default Jube keeps archived transactions for ever. A deployer who must not do so, whether on account of a data
protection retention limit or of the simple cost of storage, turns on the retention purge, and a supervisor protects
that which must be kept by placing a case under legal hold. Alongside the two sits the erasure of a single data subject
on request, and the export of all that is held about one, both of which are subject to the same protections. It follows
that this page describes four things in turn: the retention purge, legal hold, erasure and the subject access export.

## Where it lives

The four are found in three different places, for the reason that they are the business of three different roles:

| Feature                           | Where                                                                                                                        | Who                                                                                        |
|-----------------------------------|------------------------------------------------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------------|
| Retention purge                   | No page. It is set entirely by Environment Variables, and reports to the log.                                                | The deployer.                                                                              |
| Legal hold                        | The Legal hold tile of the case page, at `/cases/{id}`, which opens the Legal hold lightbox.                                 | A supervisor, holding permission 18, Read Write Case Workflow.                             |
| Erasure and subject access export | Navigate through the menu to Administration, then Governance, then Erasure and subject access, at `/administration/erasure`. | Holders of permission 78, Request Erasure and Export Subject Data, or 79, Approve Erasure. |

The Erasure and subject access page identifies a person by an archive key name and value, and is arranged as the subject
at the head of the page with the list of requests, headed Requests, beneath:

| Element                                   | Description                                                                                                                                                                                        |
|-------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Key name                                  | The name of a key that the model archives, up to 200 characters, for example AccountId.                                                                                                            |
| Key value                                 | The value of the key, up to 500 characters.                                                                                                                                                        |
| Reason, for example the request reference | The reason for the erasure, up to 1,000 characters. Required to request an erasure, and not needed to preview or export.                                                                           |
| Preview                                   | States how many archived transactions match the subject, or Nothing matches, and, where the erasure could not go ahead, the reason for refusal.                                                    |
| Request erasure                           | Raises the request, returning Recorded. Not available until the reason is given.                                                                                                                   |
| Export data                               | Downloads the subject access export as a JSON file, returning Export downloaded, or The export was cut short at the limit.                                                                         |
| Requests                                  | The latest 200 requests, each with its key name, key value, state, any reason for refusal, Requested by and the user, and the reason given. No erasure requests yet is shown where there are none. |
| Approve, Reject                           | Shown against a pending request made by somebody else, with a box labelled Reason (required to reject). Reject is not available until the reason is given.                                         |
| Retract                                   | Shown against the user's own pending request, withdrawing it.                                                                                                                                      |

The subject and its three buttons are presented only to a user holding permission 78, Approve and Reject only to a user
holding permission 79, and Retract only to a user holding permission 78. Preview, Request erasure and Export data are
not available until both a Key name and a Key value are given, surrounding spaces being removed from each. Where the
list of requests cannot be read the page reads Could not load the erasure requests., and Approve, Reject and Retract
each confirm with Recorded.

The demonstration data of a clean installation shows the protections at work, and the order in which they are applied. A
subject is refused for the first reason that holds, in the order Nothing found, Under legal hold, In an open case,
Inside the retention minimum:

| Key name and Key value | Preview reads                                                            | Why                                                                                                                       |
|------------------------|--------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------|
| AccountId, ACC-000     | Nothing matches. Nothing found                                           | No archived transaction carries that value.                                                                               |
| AccountId, ACC-441     | 12 archived transactions match this subject. In an open case             | The case on ACC-441 is open, in First Line Review.                                                                        |
| AccountId, ACC-915     | 9 archived transactions match this subject. Inside the retention minimum | Its case is closed and not held, yet its transactions are far newer than the five years of `ErasureRetentionMinimumDays`. |

It follows that no erasure of the demonstration data can proceed while the retention minimum stands at its default, and
that Request erasure upon any of the three records the request at once as Refused, with the reason, in place of Pending
approval. To follow an erasure through to Executed on a test installation, set `ErasureRetentionMinimumDays` to 0,
restart, and request the erasure of AccountId ACC-915 as one user and approve it as another. The request then reads
Approved, waiting for the engine for up to half a minute, and thereafter Executed, with a line in the form Removed 9
transactions, {nodes} graph nodes, {edges} graph edges and cleared {cases} case payloads.

The count given by Preview is of the transactions in which the value appears under that key name. ACC-441 as an
AccountId is the account that paid: the eleven cash deposits paid into ACC-441 carry it as ToAccountId, and are a
different subject so far as the key is concerned. A person known under several keys is erased by a request for each.

A request is in one of the following states:

| State                            | Description                                                                                                              |
|----------------------------------|--------------------------------------------------------------------------------------------------------------------------|
| Pending approval                 | Raised, and waiting for a second person to decide it.                                                                    |
| Approved, waiting for the engine | Approved, and not yet performed by the engine.                                                                           |
| Executed                         | Performed. The request then states the transactions, graph nodes and graph edges removed, and the case payloads cleared. |
| Rejected                         | Rejected by the approver, with a reason.                                                                                 |
| Retracted                        | Withdrawn by the person who asked.                                                                                       |
| Refused                          | Could not go ahead, either when it was raised or when the engine came to perform it, for the reason shown.               |

{% comment %}SHOT id=concepts-retention-erasure-page
     route=/administration/erasure
     steps=fill:Key name=AccountId, fill:Key value=ACC-778, click:Preview
     frame=page
     state=the Erasure and subject access page with a key name and value entered and the preview stating how many archived transactions match, and beneath it the Requests list holding one request Pending approval raised by another user with the reason box, Approve and Reject, one Executed request stating what was removed, and one Refused request showing Under legal hold
     conveys=an erasure is previewed, requested by one person and decided by another on one page, and the request remains as the record of what was removed or why it was refused
     alt=The Erasure and subject access page showing a subject identified by key name and value with a preview of the matching transactions, above a list of erasure requests in the pending, executed and refused states{% endcomment %}

![The Erasure and subject access page showing a subject identified by key name and value with a preview of the matching transactions, above a list of erasure requests in the pending, executed and refused states](concepts-retention-erasure-page.png)

## What the retention purge removes

When the `EnableRetentionPurge` Environment Variable is True the engine runs the purge every `WaitRetentionPurge`
milliseconds (86400000, daily, by default). Each pass does the following:

1. Removes archived transactions whose reference date is more than `RetentionArchiveDays` old, together with their
   archive keys, tags and versions. Zero days, which is the default, removes nothing.
2. Removes expired Ask Jooby memory and data cache rows, which are otherwise only hidden once expired.
3. Removes inbound queue rows that are logically closed (Completed or Deleted, which the application sets because it
   cannot delete) and those whose model has been deleted or no longer exists. Nothing can ever process them, so they
   would otherwise sit in the queue for ever. The dry run counts them without removing them, and a model that is still
   live is never touched.
4. Removes the fields of the Postgres backed cache hash (CacheSetHash) that the application marked deleted, in chunks of
   `RetentionPurgeDeleteLimit`. The application cannot delete, so removing a hash field only marks the row and empties
   its values, and the purge is the only thing that ever removes it. A field that is set again before the purge reaches
   it is revived and is not removed. The dry run counts the deleted fields without removing them.

A transaction is never removed while a case that was raised from it is any of these:

| Case state           | Why it is protected                    |
|----------------------|----------------------------------------|
| Open                 | Someone is still working it.           |
| Suspended (any kind) | It will come back to an analyst.       |
| Under legal hold     | A supervisor has said it must be kept. |

A transaction raised into a case that is closed and not under hold is removed after its age limit; the case itself, with
its notes, files, events and the payload copy it was created with, is not touched.

The purge is off by default and, when first turned on, only counts: `RetentionPurgeDryRun` defaults to True, which logs
how many archived transactions it would remove and removes nothing. The logged counts should be read, and only then
`RetentionPurgeDryRun` set to False. Removal is in chunks of `RetentionPurgeDeleteLimit`, such that a large backlog does
not hold a long lock. It should be kept in mind that the first run against a large archive may take a long time and
generate a good deal of write-ahead log, which is a further reason to take the dry run first and to consider the size of
`RetentionPurgeDeleteLimit`.

The version rows that reprocessing writes before it overwrites an archived transaction or one of its Archive Keys, which
are the only way back to the earlier record, are removed with the transaction by the purge and by an erasure, so a
purged or erased transaction leaves no earlier copy behind.
See [Reprocessing](../../Configuration/Reprocessing/index.html).

Nothing else removes a row. The application deletes logically everywhere else, with the `Deleted`, `DeletedDate` and
`DeletedUser` columns, and a logically deleted row stays in its table until an erasure or the retention purge reaches
it: this applies to the approval history, the case links and saved case search filters, the archive keys that a
reprocessing no longer produces, the case similarity components and graph node tags that a rebuild supersedes, the
engine snapshots and node status entries of instances that stopped, the series of a visualisation datasource that was
redefined, and the rows of an exhaustive instance dataset that was deleted. An Advanced Analytics cache entry that has
expired or been deleted is marked deleted and its stored table is emptied, so the row remains but the space is returned.

The purge connects with `PurgeConnectionString` when it is set, falling back to `ConnectionString`. In the cluster the
`jube_app` role has no delete rights by design, and `jube_purge` is the role that does; `Jube.Cluster/database.sh`
grants it delete on exactly the tables the purge touches (the archive tables, the graph tables, the two Ask Jooby
tables, the inbound queue and the cache hash) and read on `Case`.

| Environment Variable        | Default  | Description                                                                              |
|-----------------------------|----------|------------------------------------------------------------------------------------------|
| `EnableRetentionPurge`      | False    | Whether the purge runs.                                                                  |
| `RetentionPurgeDryRun`      | True     | Whether the purge only counts, and logs, what it would remove.                           |
| `RetentionArchiveDays`      | 0        | The age, in days, beyond which an archived transaction is removed. Zero removes nothing. |
| `RetentionPurgeDeleteLimit` | 1000     | The number of archived transactions removed in each chunk.                               |
| `WaitRetentionPurge`        | 86400000 | The wait between passes, in milliseconds.                                                |
| `PurgeConnectionString`     | (empty)  | The connection used by the purge and by erasure, falling back to `ConnectionString`.     |

### What the purge does not reach

`RetentionArchiveDays` is a single value for the whole deployment, and there is not, at present, a value for each tenant
or for each model.

The following is not purged, and is still kept for ever: cases, case files and notes, and the other records bound to a
case, which are the case agent runs and replays, quality reviews, research and citations, filed regulatory reports and
their versions, approvals and feedback, suppression requests, decision requests, saved views and form entries, and the
record of an Archive Key reindex (`ArchiveKeyReindex`), for which no period has yet been agreed, graph nodes and edges,
the transaction cache (which expires by itself), Ask Jooby conversations, and application logs beyond their own purge.
Ask Jooby messages and runs, the case history and the audit and security records are kept for six years by default, or
for the shorter period given for system monitoring, and each has a retention of its own as described in the next
section.

## Retention of operational and audit tables

A separate loop, the infrastructure health metrics purge (`EnableInfrastructureHealthMetricsPurge`, True by default,
every `WaitInfrastructureHealthMetricsPurge` milliseconds), removes rows in chunks of
`InfrastructureHealthMetricsPurgeDeleteLimit` from the tables that would otherwise grow for ever. Each table it purges
appears on the Performance page under Jobs and SQL as a job named `Purge:` followed by the table, whose items are the
rows deleted. It connects with `PurgeConnectionString` when that is set, and `Jube.Cluster/database.sh` grants
`jube_purge` delete on exactly the tables listed below.

Counters, batches and journals are kept for the same period as the infrastructure health metrics, seven days by default
(`InfrastructureHealthMetricsPurgeIntervalType` and `InfrastructureHealthMetricsPurgeIntervalValue`): the three cache
removal batch families (`CachePayloadRemovalBatch`, `CachePayloadLatestRemovalBatch` and
`CacheTtlCounterEntryRemovalBatch`, each purged with its entry and response time rows),
`HashCacheAssemblyInstanceJournal`, `LocalCacheInstanceKey` and `LocalCacheInstanceLru`.

Execution logs and finished queue history are kept for `OperationalLogRetentionDays`, thirty by default, where zero or
less turns the group off: `DynamicSqlQueryLog`, `VisualisationRegistryDatasourceExecutionLog` with its parameters,
`EntityAnalysisModelSampleExecutionLog`, `EntityAnalysisModelSynchronisationError`,
`SessionCaseSearchCompiledSqlExecution`, and the process outbox rows that are Done. Dead, pending and processing outbox
rows are never purged.

### The retention baseline, and who decides it

The defaults below were agreed as six years, 2190 days, for every record that is evidence, and for system monitoring
data a shorter period; the principle is to err on the side of keeping. Six years is a default and not advice: the
operator must set each period to the requirement of their own jurisdiction, and a deployment that must keep records
longer, or may keep them for less, changes the setting. A value of 0, a negative number or a value that is not a number
keeps the group for ever and deletes nothing.

> **Warning: lowering a retention setting deletes data permanently.** Rows that are older than the new period are
> removed on the next purge cycle (`WaitInfrastructureHealthMetricsPurge`, one minute by default) and cannot be recovered
> except from a backup. Set a value deliberately, read the line that the engine writes to the log at start-up, which lists
> every retention setting and its effective value, and take a backup first.

Three rules sit above the periods:

1. **Case history runs from the closure of the case.** A case event, status transition, checklist event, service level
   breach or risk assessment is deleted only when its case is closed (the case page's Closed status, with a closure
   date), has been closed for longer than `CaseHistoryRetentionDays`, and is not under legal hold. The age of the row
   does not matter: an open or suspended case, or a case that was reopened after it was closed, keeps all of its history
   however old. A closed case that has no closure date cannot be dated and is never selected.
2. **Evidential Ask Jooby runs are kept longer than telemetry.** An Ask Jooby conversation is evidence when a case
   narrative (`CaseNote.AskJoobyConversationId`) or a triage recommendation (`CaseAgentRun.AskJoobyConversationId`)
   records its id. The runs of such a conversation, and their routing decisions and guard rejections, follow
   `AskJoobyEvidentialRunRetentionDays` (2190). Every other run, routing decision and guard rejection is system
   telemetry and follows `AskJoobyRunRetentionDays` (365). A run that has no conversation cannot be evidence of a case
   and is telemetry. A parent run is kept until its child runs have gone.
3. **Legal hold overrides retention, and erasure overrides retention for the data it reaches, but legal hold overrides
   erasure.** No purge deletes a row that belongs to, or evidences, a case under legal hold: the history of the case,
   the runs and messages of a conversation tied to it by a narrative or a triage recommendation, the notifications and
   process decision log rows that carry its case id, and the process emissions whose business key is its case id. An
   erasure of a data subject is a regulatory demand and deletes regardless of any retention period, but it is refused,
   whole, with the reason Under legal hold, when a case of the subject is held; see the erasure section below. A hold
   that is lifted lets both the purge and the erasure proceed. What an erasure reaches is stated in the erasure section
   below; it does not reach Ask Jooby messages, runs, tool calls, memories or cached data, which are removed only as the
   retention on this page removes them.

The groups, what each holds, why, and the default are as follows:

| Environment Variable                 | Tables                                                                                                                                                                                                                                                                                                                                                                                                                                                                      | Why                                                                                                                                                | Default |
|--------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------|---------|
| `CaseHistoryRetentionDays`           | `CaseEvent`, `CaseStatusTransition`, `CaseChecklistEvent`, `CaseServiceLevelBreach`, `CaseRiskAssessment` and `CaseWorkflowDispatch` (the message a release hook or a workflow action sent, with its destination), counted from closure of the case (rule 1).                                                                                                                                                                                                               | The record of what was done on a case: evidence.                                                                                                   | 2190    |
| `SecurityEventRetentionDays`         | `UserLogin`, `UserLogout`, `UserInTenantSwitchLog` and `UploadScanEvent`.                                                                                                                                                                                                                                                                                                                                                                                                   | The audit of who accessed the system: evidence.                                                                                                    | 2190    |
| `WafAttackRetentionDays`             | `WafAttack`.                                                                                                                                                                                                                                                                                                                                                                                                                                                                | System monitoring of rejected traffic, not evidence, and it grows without limit.                                                                   | 365     |
| `FirstResponderRetentionDays`        | `FirstResponderInstance` where the report has finished, with its `FirstResponderResult` rows.                                                                                                                                                                                                                                                                                                                                                                               | A record of what the platform checks found at a point in time, useful after an incident and of no value once the metrics behind it have long gone. | 90      |
| `ProcessRecordRetentionDays`         | `ProcessEmission`, and `ProcessDecisionLog` only when the engine history behind it has already been deleted or there was none. Also `ProcessStepLedger` rows that finished, `ProcessTaskEmail`, `ProcessTaskCompletion` rows that were acknowledged, and `ProcessInstance` rows that have ended (never one still running), each counted from its own finish, creation or acknowledgement date. A step or an instance whose business key is a case under legal hold is kept. | The record of what a process decided, emitted and ran: evidence.                                                                                   | 2190    |
| `AskJoobyRunRetentionDays`           | `AskJoobyRun` with its tool, model, web search, OpenCorporates, embedding and rerank calls, run cost, events and commands, `AskJoobyRouting` and `AskJoobyAgentGuardRejection`, where the conversation is not evidence (rule 2).                                                                                                                                                                                                                                            | System telemetry.                                                                                                                                  | 365     |
| `AskJoobyEvidentialRunRetentionDays` | The same tables, where the conversation is evidence of a case (rule 2).                                                                                                                                                                                                                                                                                                                                                                                                     | Evidence of how a narrative or a triage recommendation was reached.                                                                                | 2190    |
| `AskJoobyConversationRetentionDays`  | `AskJoobyMessage` only; the conversation rows remain. Messages of a conversation tied to a held case are kept.                                                                                                                                                                                                                                                                                                                                                              | The record of what was asked and answered.                                                                                                         | 2190    |
| `UserNotificationRetentionDays`      | `UserNotification`, only once it has been resolved or dismissed, and never one that refers to a held case.                                                                                                                                                                                                                                                                                                                                                                  | A resolved notification is a record of action taken.                                                                                               | 2190    |
| `ActivationWatcherRetentionDays`     | `ActivationWatcher`.                                                                                                                                                                                                                                                                                                                                                                                                                                                        | A record of activations that were watched.                                                                                                         | 2190    |
| `RuleCounterHistoryRetentionDays`    | `EntityAnalysisModelActivationRuleCounterHistory` and `EntityAnalysisModelGatewayRuleCounterHistory`.                                                                                                                                                                                                                                                                                                                                                                       | The history of the counters behind activations and gateway rules.                                                                                  | 2190    |
| `ModelActivityHistoryRetentionDays`  | Deleted `EntityAnalysisModelEngineSnapshot` rows.                                                                                                                                                                                                                                                                                                                                                                                                                           | Superseded engine snapshots.                                                                                                                       | 2190    |
| `CaseKeyJournalJobRetentionDays`     | `CaseKeyJournalTagJobRow`, the previous tags that undoing a case key journal tag job needs, of jobs that finished that many days ago. The job row remains, and the job can no longer be undone.                                                                                                                                                                                                                                                                             | System data used only to undo a job.                                                                                                               | 90      |
| `OperationalLogRetentionDays`        | The execution and query logs and finished queue history described above, `SanctionRescreenHit`, `SanctionRescreenRun` and `ModelDriftObservation`. The run that holds the highest import watermark, and the newest observation of each score, are always kept, since the next rescreen and the next drift pass start from them.                                                                                                                                             | System monitoring.                                                                                                                                 | 30      |

The counters, batches, journals and infrastructure health metrics keep the seven days of
`InfrastructureHealthMetricsPurgeIntervalType` and `InfrastructureHealthMetricsPurgeIntervalValue`, unchanged. A group
set to 0 registers no purge job and opens no connection. Each purge that does run appears on the Performance page as the
job `Purge:` followed by the table, whose items are the rows deleted, and the engine writes one line to the log at
start-up, beginning `InfrastructureHealthMetricsPurgeStarter: retention in force`, giving every setting and its
effective value.

Closed-case history is found through an index on the closure date of closed cases and the case id index of each history
table, and a held case through an index on the hold flag; the lookup of an evidential conversation uses an index on the
conversation id of `CaseNote` and of `CaseAgentRun`. All are created by migration `BuildIndexesConcurrently`,
concurrently.

The retention purge described above also removes its Ask Jooby memory and cache rows and its orphaned inbound queue rows
in chunks of `RetentionPurgeDeleteLimit`, so no pass holds one long delete.

## Legal hold

A supervisor, being a user holding permission 18, Read Write Case Workflow, places a case under legal hold, giving a
reason of up to 500 characters, and lifts it again. The reason, the user and the time are recorded on the case
(`LegalHold`, `LegalHoldReason`, `LegalHoldUser`, `LegalHoldDate`). A hold can be placed on an open or a closed case.

The case page shows a Legal hold tile to supervisors, which is not presented to anybody else, and reads Not under legal
hold or Under legal hold. Selecting it opens the Legal hold lightbox. Where the case is not held the lightbox has a box
labelled Why the case must be kept and Place legal hold, which is not available until the reason is given. Where the
case is held it shows Under legal hold, the reason, Set by and the user, and Lift legal hold. The lightbox closes upon a
change being made, and a refusal by the server is shown at the top of it. Each change writes a timeline event, Legal
hold placed with the reason, or Legal hold lifted. A hold, and the quality assurance sample state of the case, survive a
later activation that escalates the case: only a person lifts a hold.

Through the API, a hold is placed with `POST /api/CaseSupervision/LegalHold`, and lifted by the same with `hold` set to
false, while `GET /api/CaseSupervision/LegalHold/{caseId}` reads the state:

```json
{
  "caseId": 1234,
  "hold": true,
  "reason": "Subject to a production order."
}
```

Submitting a regulatory report places a hold automatically, with the reason Regulatory report filed, and the placement
then writes no timeline event, such that the filing is not disclosed. For the same purpose, lifting or overwriting the
hold that a filed regulatory report placed, or any hold on a case that has a report Submitted, Acknowledged or Rejected
by the FIU (a hold already in place when the report was filed keeps its own reason), needs permission 76, Approve Case
Reports, as well as the supervisor permission, and a user without a report permission (75, File Case Reports, 76,
Approve Case Reports, or 77, View Case Reports) is told only that the case is held, and is not shown the reason, the
user or the date, where the hold is the one a filed regulatory report placed. A hold placed by a supervisor is shown in
full to any supervisor.

It should be understood that the hold protects only the transaction that the case was raised from, and not every
transaction of the same account. The whole history of a key is not protected by a hold: the other transactions of the
account remain subject to the retention purge once they pass the age limit.

## Erasing a data subject on request

A person asks for their data to be erased. Jube identifies the person by an archive key, which is to say the name of a
key that the model archives (for example `AccountId`) and its value. Two different people are involved, and the second
must be someone else, in the manner of [Maker Checker](../MakerChecker/index.html).

1. A holder of permission 78, Request Erasure and Export Subject Data, previews the subject with
   `POST /api/Erasure/Preview`, which says how many archived transactions match and, if the erasure could not go ahead,
   why. They then raise the request with `POST /api/Erasure/Request`, giving the key name, key value and a reason such
   as the data subject request reference. Only one request for a subject can be open at any time.
2. A different person holding permission 79, Approve Erasure, approves it with `POST /api/Erasure/Approve` or rejects
   it, with a reason, with `POST /api/Erasure/Reject`. The person who asked can withdraw a pending request with
   `POST /api/Erasure/Retract/{guid}`, yet can never decide it.
3. The engine, not the web request, performs an approved erasure (`EnableErasureExecution`, on by default, every
   `WaitErasureExecution` milliseconds, 30000 by default), on `PurgeConnectionString` when set. This is deliberate: in a
   cluster the `jube_app` role has no delete rights, and the request that approves an erasure never holds them.

A request is raised as follows:

```json
{
  "keyName": "AccountId",
  "keyValue": "Test1",
  "reason": "Data subject request DSR-2026-0042."
}
```

An erasure is refused, whole and with a reason, when any of the following is true. The check is made when the request is
raised, in which case the request is recorded as Refused rather than Pending approval, and again when the engine runs
it, such that a hold placed in between still stops it.

| Reason                       | Meaning                                                                                                                      |
|------------------------------|------------------------------------------------------------------------------------------------------------------------------|
| Under legal hold             | A case raised from one of the subject's transactions, or opened on the same key value, is under legal hold.                  |
| In an open case              | Such a case is open or suspended. Close it first.                                                                            |
| Inside the retention minimum | A transaction of the subject is newer than `ErasureRetentionMinimumDays` (1825, five years, by default; 0 means no minimum). |
| Nothing found                | No archived transaction carries that key and value for the tenant.                                                           |

When it proceeds it removes, in one transaction: the subject's archived transactions with their keys, key versions,
tags, tag versions and versions; the graph nodes whose key and value are the subject's and every edge touching them; and
the payload copy held on closed cases raised from those transactions, or opened on the same key value (the case, its
notes, files and events stay). The request row is kept as the record of the erasure: who asked, who approved, why, when,
and the counts removed. It holds the key value itself, and it follows that it should be treated as personal data too.

### Process data

An erasure reaches the data of the processes that ran on the subject's cases. The cases of a subject are those raised
from its transactions or opened on the same key value, and a process is on a case when its business key is the case id.
For every such process the engine does the following, in the same transaction as the rest, and in this order, such that
a failure leaves the request Approved and everything in place to be tried again:

1. The process engine is asked, through its REST interface only, to cancel each instance that is still running and then
   to delete its history. Deleting a historic instance removes with it the variables (the case ids, reasons, form values
   and agent answers a process carried), the tasks with their assignees, the identity links, the comments and the
   activity records. The engine is told the tenant, and an instance that does not belong to the tenant is left alone.
   Instances called by the instance are removed too, to a depth of eight.
2. The Jube tables that copy that data are cleared, not deleted, such that the record that a process ran remains: the
   note on an ended instance, the result and message of each step in the step ledger, the variables of each outbox event
   (an event not yet delivered is made Dead so that it cannot start anything), the event of each emission, and the
   payload, fingerprint and reason of each decision request. The inputs and outputs of each decision recorded in the
   decision log for those cases are deleted.

What is kept is the fact and not the content: the instance row with its business key (the case id), its state, outcome,
start and end, the names of the staff who claimed, completed or were emailed about a task, and the ids that tie them
together. Those hold data about staff and not about the subject, and the case itself stays as the paragraph above says.
Configuration (definitions, versions, hooks, bindings, offers and the working calendar) holds nothing about a subject.

The process engine must be reachable. Where the subject has instances in the engine and the process feature is not
enabled, or the engine does not answer, the request stays Approved and the engine reports the failure to the log on each
pass until it can be performed; nothing is partly erased. The engine's own history clean-up, set by each process's
history time to live, is a separate and later removal, and is not relied upon.

The decisions a process takes with decision tables are kept by Jube, not by the engine. Jube writes each evaluation to
its own decision log, with the case, the inputs and the outputs, and deletes the engine's history of it straight
afterwards, so the engine holds no decision history to be found. An erasure deletes the decision log rows of the
subject's cases, and any row carrying the subject's key value, in the same transaction as the rest. If the engine could
not be told to delete an evaluation, the Process status page says so until it has.

The process data is not part of the subject access export, for the same reason that case data is not: disclosing that a
process, with its escalations and reasons, ran on a subject could tip a customer off. The count of process rows cleared
is not recorded on the request.

The cluster role that performs an erasure needs the grants that `Jube.Cluster/database.sh` gives it: update on the named
columns of ProcessInstance, ProcessStepLedger, ProcessOutbox, ProcessEmission and CaseDecisionRequest, and delete on
ProcessDecisionLog. A database built with an earlier version of the script needs it run again.

What erasure does not do should be stated plainly. It does not clear case notes, case forms and form values, case
events, files or case agent runs, which are records of the case and stay with it; it does not reach Ask Jooby
conversations at all, whether an analyst began them or a process agent step created them, nor the other Ask Jooby tables
that name a conversation (messages, runs, tool calls, memories, cached data, compaction summaries, files, routing, guard
rejections, workflow steps and the dynamic SQL log), because they are retained for regulatory compliance and a
deployment that needs them removed must decide that separately; and the key value remains on the case, the notes and the
events that carry it. It removes whole transactions, so another person named inside the payload of the same transaction
is erased with it. It does not reach the transaction cache, which expires by itself. And field encryption uses one key
for the whole deployment, so a person cannot be erased by destroying a key, only by deleting rows.

Every table of the case family (those whose names begin `Case`), of the sanction rescreen and the user notifications is
classified in `ErasureCoverage`, and a test fails when a new one is added without a classification and a reason. The
cleared payload copy on a closed case is the only erasure among them. The records of a case (notes, files, events,
checklist events and overrides, form entries and values, agent runs and replays, quality reviews, research and its
citations, suppression requests with their approvals and transactions, assessments, links, tags, saved views and the
messages a workflow dispatched) stay with the case, as the paragraph above says, and leave only through
`CaseHistoryRetentionDays`, which never reaches a case under legal hold. A filed regulatory report, with its versions,
approvals and feedback, is kept to meet the legal obligation that required it, and an erasure does not reach it. The
rescreen hits, which hold a screened name, are purged by `OperationalLogRetentionDays`, and a resolved or dismissed user
notification by `UserNotificationRetentionDays`. The configuration of case workflows holds no data about a data subject.

## Subject access export

`POST /api/Erasure/Export`, under the same permission 78, returns every archived transaction of a subject, oldest first,
as one JSON bundle: for each its entry guid, model, dates and the archived record, which holds the payload and the
values Jube derived from it. At most 10,000 transactions, and at most 64 MB of archived records, are returned, and the
bundle says when it was cut short. Case data and regulatory report data are deliberately not included, for the reason
that disclosing them could tip a customer off. Every export is audited.

## Permissions and security

The permission for each action is as follows, a user without it receiving 403:

| Action                                                           | Permission                                                          |
|------------------------------------------------------------------|---------------------------------------------------------------------|
| Place, lift or read a legal hold                                 | 18, Read Write Case Workflow                                        |
| Lift or overwrite the hold placed by a filed regulatory report   | 18, Read Write Case Workflow, and also 76, Approve Case Reports     |
| Preview a subject, request an erasure, retract one's own request | 78, Request Erasure and Export Subject Data                         |
| Export the data of a subject                                     | 78, Request Erasure and Export Subject Data                         |
| Approve or reject an erasure                                     | 79, Approve Erasure                                                 |
| List the erasure requests                                        | 78, Request Erasure and Export Subject Data, or 79, Approve Erasure |

Every mutation needs the antiforgery token for cookie sessions, erasure requests are scoped to the tenant of the caller,
and each preview, request, decision and export is written to the audit log. The retention purge and the performing of an
erasure are carried out by the engine, never by a web request.
