---
layout: default
title: Upgrading from the Previous Release
nav_order: 4
parent: Getting Started
---

# Upgrading from the Previous Release

This page lists everything in this release that breaks, or changes the behaviour of, a deployment that was running the previous release, which is to say the release on the master branch before the vue-vapor branch was merged. Each entry says what changed, who is affected and exactly what to do. A new installation has nothing to upgrade and can ignore the page.

The database is migrated by the application when it starts, and nothing is run by hand. Take a backup of the database first, because the migrations rename tables and the retention purge, described below, deletes rows permanently on its first cycle. Read the log of the node that migrates: where a migration cannot decide for you it writes a notice and leaves the data alone, and the entries below say which notices to look for.

The entries are in two groups: those that need something doing before or just after the upgrade, and those that change behaviour and need nothing but to be known. A list of the routes that moved ends the page, followed by how to check each entry after the upgrade.

## Needs action

### Hook credential variables are named for their tenant

A release hook of a case workflow, and a response elevation range, can name an Environment Variable whose value is sent as a credential in a header. The name used to be any `JUBE_HOOK_` followed by capitals, digits and underscores, and was read for every tenant, which let the administrator of one tenant send another tenant's secret, or the platform's, to a host of their choosing. The name must now be `JUBE_HOOK_T`, the number of the tenant, an underscore and the name, for example `JUBE_HOOK_T1_PAYMENTS`, and the variable is read only for the tenant whose number it carries. The reserved prefix `JUBE_HOOK_ALLOWED_` is refused as before.

Who is affected: a deployment that has exported a `JUBE_HOOK_` variable and named it in a hook or a range. A deployment that named none is not affected, and nothing seeded names one.

What to do: for each such variable, export it again under the new name, for the tenant's registry number (1 for the first tenant, which is the only one in a deployment that has never added another), then open the hook or the range and change the credential variable to the new name. A hook still holding the old name is refused when it is saved, and sends no credential when it fires. See [Outbound Host Policy](../../Configuration/Administration/OutboundHostPolicy/index.md).

### The cache settings begin with Resp, not Redis

Fourteen settings that name the cache server were renamed from `Redis` to `Resp`, for example `RedisConnectionString` is now `RespConnectionString`. The former names are still read, so a deployment keeps its cache server, and a warning is written to the log at start-up for each that is set. They are read in this release only.

Who is affected: every deployment that sets any of the fourteen Environment Variables, in a compose file, a Helm values file, a secret or a service definition. A deployment that set none uses the defaults and is not affected.

What to do: rename each variable in the deployment files to the name in the table on the [Environment Variables](../../Concepts/EnvironmentVariables/index.md) page, and restart. The start-up log then holds no warning of this kind. If both a former and a new name are set, the new name is used.

### The retention purge deletes on its first cycle

The infrastructure health metrics purge is on by default (`EnableInfrastructureHealthMetricsPurge`). In the previous release it removed infrastructure metrics, and it now also removes the records listed on the [Data Retention and Legal Hold](../../Concepts/Retention/index.md) page, each past its own period: operational logs and finished queue history after 30 days (`OperationalLogRetentionDays`), the sanction rescreen results and model drift observations with them, the history of closed cases that are not under legal hold, the security events (sign in, sign out and tenant switch), the process records, resolved notifications, the activation watcher, the rule counter history, superseded engine snapshots and the Ask Jooby messages after 2,190 days, six years, the Ask Jooby runs that are evidence of a case after 2,190 days and those that are not after 365 days, the rejected traffic log (`WafAttackRetentionDays`) after 365 days, and the undo data of case key journal jobs after 90 days. The periods match the defaults in the page and are checked against it by a test. The first cycle after the upgrade, within a minute of the start, deletes everything already older than its period, and the deletion cannot be undone.

Who is affected: every deployment whose database holds rows older than those periods, which in practice is every deployment that has run for longer than 30 days.

What to do: take the backup before the upgrade. Read the log line the engine writes at start-up, which begins `InfrastructureHealthMetricsPurgeStarter: retention in force` and lists every period. To keep a group for ever set its variable to 0 before the first start of this release, for example `OperationalLogRetentionDays=0`; to lengthen or shorten it set the number of days. A cluster whose database was built before this release must run `Jube.Cluster/database.sh` again, because it grants the purge role the new tables.

### The second factor is enrolled with a code from an administrator

The anonymous route that issued a TOTP secret to anyone who knew a password is closed, because a password thief could enrol first and lock the owner out. A user is now enrolled with a single use code that an administrator issues, and the upgrade clears any pending secret that was never confirmed, so nobody keeps a half enrolled secret that was made earlier.

Who is affected: a deployment that uses the Totp second factor for any user who has not yet confirmed an authenticator. Users who already confirmed one are not affected.

What to do: for each user who is yet to enrol, an administrator with permission 35 opens Administration, Platform, Security, Users, the user, and chooses Reset authenticator on the Sign-in tile, which shows the code once; the user signs in and types it, with the password, to receive their secret. A code works until the user confirms their authenticator or MfaTotpEnrolmentCodeLifetimeHours (72 unless changed) have passed, and typing it ignores case, spaces and hyphens. See [Authentication](../../Concepts/Authentication/index.md).

Authenticator set up also has a confirm step. A secret made at set up is pending until the user types the first code into the sign-in page, which sends it to `POST /api/Authentication/TotpEnrolmentConfirm` and signs them in; until then the sign-in refuses the secret, as it refuses a wrong code. A client of the sign-in API that set up an authenticator by sending the first code to `ByUserNamePassword` must call `TotpEnrolmentConfirm` instead. The confirm request is its own document, `TotpEnrolmentConfirmRequestDto` (`userName`, `password`, `mfa`), and answers 400 with the validation messages when a field is missing or the code is not six digits. The enrolment code is no longer used up when the secret is stored: it is cleared when the authenticator is confirmed, so a user who did not finish can start again with the same code until it expires. Authenticators confirmed before the upgrade are unaffected. A secret that was pending when the earlier enrolment code migration ran was cleared, and one made since by a code that had already been used is cleared by the migration that adds `TotpEnrolmentCodeIssuedDate`; those users ask an administrator for a code once. An administrator's Reset authenticator recovers any user.

### OAuth and OpenID Connect sign in no longer uses a display name

The Jube user name is taken from the claim `preferred_username`, and failing that `upn`, then `email`, then `sub`. The display name claims, such as `name`, are no longer used, because on a shared identity provider a person who can edit their display name could sign in as another user, the Administrator included.

Who is affected: a deployment with `OAuthAuthentication` True whose Jube user names equal the display names of the identity provider, and whose provider sends none of the four claims. Their sign in is refused and recorded in the login audit as a failure.

What to do: make the identity provider send one of the four claims, and make the Jube user name equal its value, renaming the Jube user where it differs.

### The notification consumer follows EnableNotification, and EnableCallback is removed

The notification consumer for RabbitMQ was gated on `EnableCallback` and is now gated on `EnableNotification`, as its documentation said, and the consumer of the `jubeInbound` queue now starts whenever RabbitMQ is configured. Nothing reads `EnableCallback` any more, so it has been removed from the defaults of the application, from the Helm values and from the cluster compose files, and a deployment that still sets it is not refused but the value is ignored: HTTP callbacks are always available and `CallbackTimeout` still sets how long an uncollected one is kept. A node with `EnableNotification` True, which is the default, therefore consumes the notification queue whatever it has for `EnableCallback`. The cluster compose file no longer sets `EnableCallback` on jube-jobs, and leaves `EnableNotification` at its default of True on every role, so every role consumes the notification queue, and the consumers share the queue.

Who is affected: a deployment that sends notifications over AMQP and set `EnableCallback` False on a node to keep that node from consuming them.

What to do: to keep a role from consuming, set `EnableNotification` to False on it. Setting `EnableCallback` False no longer does anything, and the line can be deleted from your own compose, Helm or environment files.

### The seeded Content-Security-Policy no longer allows inline script

The `Content-Security-Policy` that a fresh database is seeded with allowed `'unsafe-inline'` and `'unsafe-eval'` for script, left over from the Razor pages. A migration now removes `'unsafe-inline'` from `script-src`, so the policy reads `script-src 'self' 'unsafe-eval'`, and the client shell no longer carries an inline script. `'unsafe-eval'` stays, because the query builder of the rule and filter editors needs it, and `'unsafe-inline'` stays for style.

Who is affected: a deployment that serves an inline script of its own through a reverse proxy that injects one into the page. Only a row that still holds the seeded policy is changed, so a deployment that edited the `Content-Security-Policy` row keeps its own.

What to do: nothing, unless your proxy injects scripts into the client shell, in which case serve them from a file of the same origin, or put the policy you need in the row. The change takes effect when the instance restarts, as the headers are read once at startup.

### Reassigning a process task needs permission 18 to hand over the case lock

Reassigning a process task now gives the case lock to the new assignee, through case supervision. That needs permission 18, Read Write Case Workflow, as well as permission 84. Without 18 the task is still reassigned, the lock stays where it was, and a warning is logged. Before, an unlocked case was locked to the administrator who reassigned it.

Who is affected: an administrator who holds 84 and not 18.

What to do: grant 18 to the roles that reassign process tasks, or accept that the new assignee takes the lock themselves.

### The demonstration users have no usable password

`Reviewer`, `Supervisor` and `Analyst` used to be created with their user name as their password. A migration replaces that password, where it is still unchanged, with one that nobody knows and that is expired. A user whose password was changed is not touched.

Who is affected: a deployment that signs in as one of those three with the user name as the password, including a test environment.

What to do: sign in as `Administrator`, open Administration, then Platform, then Security, then Users, choose the user and choose Temporary password on the Sign-in tile. See the [Manual Testing Guide](../../Testing/ManualTestingGuide.md).

### HTTP Adaptation validates the certificate by default

`HttpAdaptationValidateSsl` now defaults to True, so the TLS certificate of the endpoint a HTTP Adaptation calls is checked. A tenant with its own URL uses its own setting, which also defaults to validating.

Who is affected: a deployment that calls an endpoint with a self-signed, expired or mismatched certificate, which now fails every call.

What to do: install a certificate the host trusts. Only against a development endpoint, set `HttpAdaptationValidateSsl` to False to return to the previous behaviour.

### Reporting SQL against renamed tables

The seven cache metric tables that began `Redis` now begin `Resp`: `RespCallCounter`, `RespConnectionEvent`, `RespConnectionMultiplexerMetric`, `RespMetric`, `RespSentinelEvent`, `RespSentinelStatus` and `RespSlowOperation`, and a column named for Redis in them was renamed in the same way. The tables whose names began `AdvancedAnalyticsInstance` or `AdvancedAnalyticsTrainedModel` now begin `AskJoobyAnalyticsInstance` and `AskJoobyAnalyticsTrainedModel`.

Who is affected: a report, a dashboard datasource or a database view that reads those tables by name.

What to do: change the names in the SQL. Datasources and visualisations written in the application are not rewritten for you.

## Changes in behaviour

### Per-rule notifications are carried onto the range of their level

A notification is sent only from a response elevation range, and the notification of an activation rule is no longer read. For each model the upgrade carries a rule's notification (channel, destination, subject and body) onto the range of the level the rule elevates to, where exactly one active rule at that level had a notification and the range had none, and logs a notice naming each rule it carried. Where two or more rules at a level had one, where the rule did not elevate the response, where it named no destination or where the range already notified, nothing is carried and the notice says so.

What to do: read the notices, and for each rule named as not carried open the response elevation range of its level and set the notification there, as described on the [Response Elevation Ranges](../../Configuration/Models/ResponseElevationRanges/index.md) page. A range notifies when the highest level a transaction reaches resolves to it, where the rule notified whenever it activated, so a rule that activated beneath a higher level now notifies only when no higher range is reached.

### Export packages of the previous release can still be imported

The `.jemp` file written by this release has a new layout and cannot be read by the previous release. A file written by the previous release, or an earlier one, is still read by this one.

What to do: to import such a file set `PreservationSalt` to the value of the deployment that exported it, where it had one, and enter the file's password. `JempFileLegacyEncryptionFallback` is True by default and lets the earliest files, which used a fixed initialisation vector, be read too. A file exported now needs neither. See [Preservation](../../Configuration/Preservation/index.md).

### A request with an API Key reads the user's state

An API Key request is checked against the state of its user in PostgreSQL, so that a deactivated user, a locked user or a disabled tenant is refused. Each node remembers that state for `ApiKeyUserStateCacheSeconds`, five seconds by default, so the invoke route reads the database once per user in that window and not on every request.

What to do: nothing, unless a block must take effect on the instant, in which case set the value to 0 and accept a read for every request. A request whose state cannot be read is refused with 401. See [Authentication](../../Concepts/Authentication/index.md).

### A summing TTL counter no longer takes a negative value

A refund or a reversal used to reduce a summing TTL counter, and the increment is now skipped when it would be negative or not a finite number. What to do: where a refund must count, feed a separate counter with the absolute value of the amount. See [TTL Counters](../../Configuration/Models/TTLCounters/index.md).

### Text over its limit only because of spaces is refused

The reason of a case analyst assessment and the owner, intended purpose and human oversight of a model governance record are measured as sent and not after trimming, so text over its limit only on account of spaces at its ends answers 400. A case whose workflow has no model, or a model with no tenant, now fails every case risk sweep, because the read is scoped to the tenant. What to do: trim the text in the client, and give every case workflow a model that has a tenant.

### Case close refusals carry a message in the user's language

A case update that is refused on the closed status, the closed reason or the closed reason note now carries a message in the language of the user, where it carried only its error code. The error codes are unchanged, so a client that matches on the code needs no change. What to do: nothing, unless a client matches on the absence of a message. See [Working, Closed, Diary and Suspend](../../Configuration/CaseManagement/WorkingClosedDiarySuspend/index.md).

### The graph is built one cycle later and retention is exact to the day

The graph build reads archive rows up to the previous cycle, so that a row that commits late is not skipped, and a row appears in the graph one `WaitGraphBuild` interval later than before; a database that already skipped rows recovers them by resetting `GraphBuildState`. The graph retention job now deletes every graph event older than `GraphRetentionDays`, in chunks, including those in the default partition and those inside a monthly partition that is kept, where it used to drop whole months only. Take a backup before the upgrade if events older than `GraphRetentionDays` matter.

### A graph picture too large to draw answers 400

`POST /api/Graph/Render` and `POST /api/Graph/Capture` answer 400 with the error code `RenderTooLarge` for a neighbourhood that would draw more than 150 shapes, where they answered 500.

### Process starts and approved decisions

A process start that times out at the client keeps its unconfirmed row, which a retry adopts or a sweeper settles after ten minutes, where it was abandoned and a retry started a second instance. A decision that is approved is claimed before it is applied, so a request that is withdrawn while the apply runs waits and is refused with 409, and the case is not closed after a withdrawal.

### The MessagePack client sends an explicit null as nil

In `WireSerialisationMode` MessagePack the single page application sends an explicit null in a number, boolean, date or Guid member as nil, which the server refuses with 400, where it used to send the default value. Only a custom client that sends such a null is affected.

### Older client builds are retired once, at the first release after the upgrade

The server keeps the newest two client builds. Builds published by a release before the retention index existed are found the first time a build is published after the upgrade (a key scan for their listings in the shared store, done once and recorded by the field `LegacyScan` of the `ClientBuild:Index` hash) and retired like any other, so the first release after the upgrade removes every build older than the previous one.

Who is affected: a deployment that serves a tab from a build two or more releases old; that tab keeps what it loaded and asks the network for anything else. What to do: nothing.

### A library process suspended by the guard is repaired at the next start

If a deployment guard version bump suspended a process Jube installed, the next start installs the library's document as a new approved version and leaves the suspended version as history; a version suspended by a person is never replaced.

Who is affected: deployments whose library processes were suspended by the guard. What to do: nothing.

### The seeded Reviewer has its own role

Reviewer used to be created in Administrator's role. It is now created in a role of its own, Process Reviewer, which holds the same permissions as Administrator at the time, as Process Supervisor and Process Analyst do. A migration moves an existing Reviewer to the new role only while it still sits in Administrator's role and has not been edited; a Reviewer given another role by hand is left alone.

Who is affected: deployments with the seeded demonstration users. What to do: nothing; permissions granted to Administrator later are not copied, so grant them to Process Reviewer if Reviewer needs them.

### The seeds no longer add anything under a renamed example model

When a person has changed the demonstration model, even only renamed it, the seeds no longer create a Case Workflow or statuses under it; everything goes to the demonstration copy. A database that already received them keeps them.

Who is affected: databases whose example model was renamed before the seeds ran. What to do: nothing.

### The Cases list is new, and a filter's columns and order are used again

The list of the earlier Cases page showed one column for each column its filter stored, sorted by the order the filter stored, and was capped at the first 100 cases. The list of this release always has its own columns, namely the selection box, the risk, the case with its key and value, why it needs attention, the value, when it is due, the status with the lock and, where permitted, the process, followed by Peek and Open. It adds a page of more cases by Load more, instead of stopping at 100.

Case Workflow Filters and saved searches stored by the earlier release keep their columns and their order, and nothing is migrated. Where a filter stores columns they follow the list's own columns, in the order stored, with the names the filter builder gives them. A stored case key, case key value, case number, status, lock or lock holder is not shown a second time, because the list's own columns already show it. The filter's order applies as the Order control's As filter, selected when the filter is chosen, with the case number breaking ties. A field a stored filter names that is no longer offered, such as a payload field since removed, is skipped. The seeded OpenCasesNotLockedByCreatedDate filter carries columns and an order, so a fresh installation shows them.

Who is affected: every deployment with filters that store columns. What to do: nothing; open a filter in the Cases page and, where a column is not wanted, remove it under Columns and order in the filter.

## Routes that moved

The routes whose spelling the previous release shipped are served under that spelling, in particular the ten groups that carry `ByCasesWorkflow...`: `CaseWorkflowAction`, `CaseWorkflowDisplay`, `CaseWorkflowFilter`, `CaseWorkflowForm`, `CaseWorkflowMacro`, `CaseWorkflowPriority`, `CaseWorkflowStatus` (the `ActiveOnly` routes), `CaseWorkflowXPath`, `EntityAnalysisModelRequestXPath` and `SessionCaseJournal`. Nothing needs changing in a client of those.

Some routes were renamed in this release for a reason of naming only. The previous spelling is still served beside the new one, with the same behaviour and the same permissions, and is left out of the generated API description. A client keeps working unchanged, and moving to the new spelling is optional:

| Previous release (still served) | New spelling |
|---|---|
| `GET /api/RedisCallCounter`, `RedisConnectionEvent`, `RedisConnectionMultiplexerMetric`, `RedisMetric`, `RedisSentinelEvent`, `RedisSentinelStatus`, `RedisSlowOperation` | the same names beginning `Resp`, for example `GET /api/RespMetric` |
| `/api/AdvancedAnalyticsInstance` and `/api/AdvancedAnalyticsModel`, every route beneath them | `/api/AskJoobyAnalyticsInstance` and `/api/AskJoobyAnalyticsModel` |
| `GET /api/UserRegistry/ByEntityAnalysisModelGuid/{roleRegistryGuid}` | `GET /api/UserRegistry/ByRoleRegistryGuid/{roleRegistryGuid}` |
| `POST /api/GetByVisualisationRegistryDatasourceCommandExecutionQuery/{id}`, a JSON array of parameters in, the rows out | `POST /api/VisualisationRegistryDatasource/{id}/Card`, which takes an object and answers one card |

The following changed in a way that cannot be served under the previous shape, and a client that calls the previous route or shape receives the answer shown:

| Previous release | This release |
|---|---|
| `POST /api/CaseFile/Upload` as a multipart form of `files`, `caseKey`, `caseKeyValue` and `caseId` | The same route takes one serialised body, in the wire format the application is configured for: `caseKey`, `caseKeyValue`, `caseId`, optionally `caseNoteId` or `caseResearchId`, `fileName`, `contentType` and `content` (base64 text in JSON, bytes in MessagePack). A multipart form is refused with 415. The file is capped at 25 MB and is scanned when a scanner is configured. |
| `POST /api/CaseFile/Remove`, with `id` in a form body | `DELETE /api/CaseFile/{id}`. No application endpoint takes a scalar from a form, so the identifier is in the route; the old route answers 404 or 405. Removal on a case locked to another user now answers 409 `CaseLocked` unless the caller holds permission 18. |
| `POST /api/SanctionEntrySource/Import`, with `id` and `files` in a multipart form | `POST /api/SanctionEntrySource/{id}/Import`, with only `files` in the multipart form. A request with no identifier in the route is refused (404 or 405). |
| `GET /api/Preservation/ExportPeek`, which answered the export as JSON | Removed with the stored peek it read, which the preservation redesign replaced; the route answers 404. `GET /api/Preservation/Summary` answers the counts per kind, and `POST /api/Preservation/ImportPreview` answers what importing a file would add, change and remove. Neither returns the content of the export. |

## Checking the upgrade

1. Start the application against a copy of the database first. The first start migrates it; the start-up log shows the warnings for former setting names and the notices for notifications, and nothing in it is an error.
2. Open the log line beginning `InfrastructureHealthMetricsPurgeStarter: retention in force` and confirm every period is the one you want before the first cycle runs.
3. Sign in as `Administrator`, open Administration, then Platform, then Security, then Users and issue a temporary password for a seeded demonstration user, then sign in as that user.
4. Open a response elevation range that had a notifying rule and confirm the notification is the rule's; open one that was named in a notice and set it.
5. Where hooks name a credential, open one and confirm the name carries the tenant number, then make the hook fire from a case.
6. Call a route of the table above and a route of the ten groups with the API Key of a client, and confirm 200 and 404 as stated.
