---
layout: default
title: Upgrading from Version 1 to Version 2
nav_order: 4
parent: Getting Started
---

# Upgrading from Version 1 to Version 2

This page is for a deployment running version 1 that is moving to version 2. It sets out what changes, what to do before
and just after, the work for a database administrator, and how to check the result. A new installation has nothing to
upgrade and can ignore the page.

The database is migrated by the application when it starts, and nothing is run by hand unless this page says so.

## Read this first

The upgrade can take hours on a large installation, and the application does not start until it has finished. The node
that migrates opens no port, answers no health check and processes nothing while it runs. Take a backup, rehearse on a
copy of the database of the size of the real one, and time it, before choosing the window.

Six migrations are new in version 2. The node runs them in this order, and every other node waits for the last:

| Migration (log prefix)                         | What it does                                                                                                                                                                                                               | What its duration grows with                                                                                                                                                                                             |
|------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Database Migration                             | Renames, creates and alters tables, carries existing rows onto them, and rewrites the stored names as tokens. It is one transaction, so an interruption rolls all of it back and it starts again from its beginning.       | The rows of `CaseEvent` and `Case` (the status history of every case), `CaseFile`, `DotNetRuntimeMetric` (every row is updated) and `WafAttack` and the `CacheSetHash` tables (indexes built while the table is locked). |
| Seed Demonstration                             | Adds the catalogues and the demonstration, see [what the upgrade leaves alone on a database in use](#what-the-upgrade-leaves-alone-on-a-database-in-use), and rewrites the hash of every sanction entry that has a source. | The rows of `SanctionEntry`.                                                                                                                                                                                             |
| Write Archive Key History And Make Keys Unique | Walks the whole of `Archive`, see [Archive Key history](#archive-key-history).                                                                                                                                             | The rows of `Archive`, the rows of `ArchiveKey` and the number of fields flagged Archive Key.                                                                                                                            |
| Build Indexes Concurrently                     | Builds 131 indexes one after another without blocking writers, see [Indexes](#indexes).                                                                                                                                    | The size of the table each index is on, most of all `Archive` (the index of held payments reads every row) and `ArchiveKey`.                                                                                             |
| Move Hash Fields To Top Level Keys             | Moves the cached payloads and the invoke idempotency records to keys of their own, see [Cached payloads move to their own keys](#cached-payloads-move-to-their-own-keys).                                                  | The number of records in the cache, which is held in Resp and not in PostgreSQL.                                                                                                                                         |
| Add Model Test Request Permission              | Adds permission 97, Send Model Test Request, for the [Test request](../../Configuration/Models/TestRequest/index.html) card of a model, and grants it as other new permissions are granted.                                | Nothing.                                                                                                                                                                                                                 |

The preflight prints the row counts of `Archive`, `ArchiveKey`, `Case`, `CaseEvent` and `CaseFile`; the other tables
named above are not counted, so rehearse on a copy.

How to watch it: each migration writes to the application log and to the console, every line beginning with the name of
the migration and `upgrade:`, for example `Seed Demonstration upgrade: seeding the Ask Jooby demonstrations.`. The
Archive Key walk names itself `Archive Keys`, as in
`Archive Keys upgrade: walked Archive to identity 41000000 of 82000000 (50.0%).`. A stage is announced as it starts, a
long loop reports at least every ten seconds, and the migration ends with `finished`. An index build that is running
writes the line that announces it and nothing more, and can be watched in `pg_stat_progress_create_index`. A migration
that has ended is recorded in `VersionInfo`.

How it resumes: start the node again with the same settings. The first migration begins again from its start. The seeds
are written to be repeated, and record what they applied in `SeedProvenance`. The Archive Key walk continues from the
last committed batch. The index builds skip an index that exists and rebuild one an interruption left invalid. The cache
move continues from where it stopped. A start after all six have ended runs none of them again, skips the preflight and
only analyses tables that have never been analysed.

Exactly one node migrates. `EnableMigration` is True unless it is set, so set it to False on every node but one. The
Jube Cluster compose file and the Helm chart set it True on the jobs service alone. A second node with it True waits for
the first to finish and finds nothing left to do.

The health checks of the platform that runs the container have to outlast the migration. The root compose file marks the
container unhealthy after 10 minutes, and the startup probe of the Helm chart (`templates/deployment.yaml`) restarts the
container after 15 minutes, so lengthen both for the upgrade, or the restart interrupts the migration and the first
migration begins again.

The [platform hold](../../Configuration/Administration/PlatformHold/index.md) does not delay the migration. The node
that migrates migrates whether or not the platform is held and then waits for the hold to be released, and every other
node waits for the schema and then for the hold. A version 1 database has no hold, so there is nothing to hold before
the first start: the cache move engages the hold itself and releases it.

## What changes

| Area                                                             | Version 1                                                          | Version 2                                                                                                | Action                                                                                                              |
|------------------------------------------------------------------|--------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------|
| User interface                                                   | Razor pages in the server                                          | A single page application over the same API; pages have new addresses, and the old ones redirect to them | Re-save bookmarks and links when convenient.                                                                        |
| Cache of the Docker Compose quickstart and the Jube Cluster      | Redis (Sentinel in the cluster)                                    | Redis (Sentinel in the cluster)                                                                          | [Choose the cache](#choose-the-cache).                                                                              |
| Cache settings                                                   | Named `Redis...`                                                   | Named `Resp...`                                                                                          | [Rename them](#the-cache-settings-begin-with-resp-not-redis).                                                       |
| Cluster secrets                                                  | `REDIS_PASSWORD`                                                   | `RESP_PASSWORD`, plus `FLUXNOVA_DB_PASSWORD` and `CASE_SIMILARITY_HASHING_KEY`                           | [Create them](#new-secrets-for-a-jube-cluster).                                                                     |
| Application schema                                               | `public`                                                           | `jube` for a new database; an existing one keeps working in `public`                                     | Optional [move](#moving-a-database-from-public-to-jube).                                                            |
| Processes                                                        | None                                                               | Business processes on a Fluxnova engine, schema `fluxnova`, off unless switched on                       | See [Processes](../../Configuration/Models/Processes/index.md).                                                     |
| Work queued after a response                                     | In the instance                                                    | Held in Resp, in [message queues](../../Concepts/Architecture/index.md#message-queues)                   | Size the memory of the cache, and `RespMemory` or `RESP_MEMORY`, for the longest outage the queues are to ride out. |
| Archive Key history                                              | Written from the moment a field was flagged                        | Written for the whole archive on upgrade                                                                 | [Plan for it](#archive-key-history).                                                                                |
| Export packages                                                  | Version 1 layout                                                   | New encrypted layout, version 1 files still read                                                         | [Notes](#export-packages-of-version-1-can-still-be-imported).                                                       |
| Visualisation access                                             | Roles on the visualisation and on each of its tiles and parameters | Roles on the visualisation only                                                                          | [Check before upgrading](#visualisation-access-is-held-at-the-visualisation-only).                                  |
| Visualisation parameter names                                    | Stored as typed; spaces read as `_` when a tile ran                | Stored as the token the SQL uses, existing names rewritten by the upgrade                                | [Notes](#visualisation-parameter-names-are-stored-as-their-sql-token).                                              |
| Request field names, and the fields that name them               | Stored as typed; spaces read as `_` when a model loaded            | Stored as the token rule code uses, existing names rewritten by the upgrade                              | [Notes](#request-field-names-are-stored-as-their-rule-code-token).                                                  |
| Names of the rules and other entities of a model                 | Stored as typed; spaces read as `_` when a model loaded            | Stored as the token rule code and the response use, existing names rewritten by the upgrade              | [Notes](#names-of-model-rules-and-entities-are-stored-as-their-token).                                              |
| Graph Recall and Svirfd names                                    | Refused unless letters and digits only                             | Stored as the token rule code and the response use                                                       | [Notes](#graph-recall-and-svirfd-names-are-stored-as-their-token).                                                  |
| Override, Case and Response Elevation keys of an Activation Rule | Stored as typed; a space never matched the request field           | Stored as the token of the request field, existing keys rewritten by the upgrade                         | [Notes](#the-keys-of-an-activation-rule-are-stored-as-the-token-of-the-request-field).                              |
| Outbound calls of macros and actions                             | Any address called                                                 | Addresses on the machine or a private range refused until allowed                                        | [Allow the hosts](#case-workflow-endpoints-on-a-private-address-are-refused-until-they-are-allowed).                |
| Host names                                                       | Any `Host` header answered                                         | Only the names in `AllowedHosts`, localhost by default                                                   | [Set them](#the-application-answers-only-the-host-names-it-is-given).                                               |

Version 2 also adds Ask Jooby conversations and runs monitoring, the redesigned case page, the network graph, regulatory
reports, preservation, platform hold and more, described on the pages of this documentation. Those add tables and do not
need action.

## The order of an upgrade

1. Read this page, and take a backup of the database. Migrations rename tables, and the retention purge deletes rows
   permanently on its first cycle.
2. Run the [preflight](#the-preflight) against the database, then rehearse on a copy of it, and read the log of the node
   that migrates: where a migration cannot decide for you it writes a notice and leaves the data alone.
3. Prepare the deployment files: [choose the cache](#choose-the-cache), rename
   the [cache settings](#the-cache-settings-begin-with-resp-not-redis), create
   the [secrets](#new-secrets-for-a-jube-cluster), and check the other entries under Needs action.
4. Stop every node that writes to the database, including the invocation nodes, for
   the [Archive Key history](#archive-key-history).
5. Stop every application node of the older build: it cannot
   read [cached payloads once they have moved](#cached-payloads-move-to-their-own-keys). Where the running build has
   the [platform hold](../../Configuration/Administration/PlatformHold/index.md), hold the platform first; the migrating
   node migrates while it is held. Start one node (in a cluster, the jobs node) with `EnableMigration=True` and every
   other node with it False, allow it to migrate to the end and verify, then start the rest and release any hold you
   engaged. A node of version 2 started before the migration has ended waits for the schema, and then for the hold. On a
   cluster run `Jube.Cluster/database.sh` again so that the new accounts and grants exist.
6. Work through [Checking the upgrade](#checking-the-upgrade).

The server needs the `vector` (pgvector) and `pg_trgm` extensions, which the migration account must be allowed to
create, and PostgreSQL 16 or later, which the preflight enforces whether or not there is Archive Key history to write.

The entries below are in groups: those that need something doing, the work for the database, and the changes of
behaviour that need only to be known. A list of the routes that moved ends the page, followed by how to check each
entry.

## Needs action

### Choose the cache

The Docker Compose quickstart and the Jube Cluster use Redis, and no move of the cache is needed. Redis is the only
supported cache. To move the cache to another server and keep its contents, hold the platform and copy the keys with
the [CLI RESP Key Migration](../../Concepts/CLI/RespKeyMigration/index.md), as set out
in [Platform Hold](../../Configuration/Administration/PlatformHold/index.md). A single node quickstart that simply
switches starts with an empty cache. An existing `resp` volume from a Garnet build is not read by Redis and is dropped,
so the queue starts empty, and the host is to be monitored for memory and disk.

### New secrets for a Jube Cluster

The stack of `Jube.Cluster` declares secrets that version 1 did not: `RESP_PASSWORD` (the cache password, in place of
`REDIS_PASSWORD`), `FLUXNOVA_DB_PASSWORD` (the Postgres account of the process engine) and `CASE_SIMILARITY_HASHING_KEY`
(the key of case similarity; similarity vectors are not built without it). A stack deploy fails while a declared secret
does not exist. Create only the missing ones, and do not run `secrets-init.sh` again, because it replaces every secret:

```bash
LC_ALL=C tr -dc 'A-Za-z0-9_-' </dev/urandom | head -c 16 | docker secret create FLUXNOVA_DB_PASSWORD -
```

Give `RESP_PASSWORD` the value `REDIS_PASSWORD` had if the cache keeps its password. Then deploy the stack and run
`database.sh`. A quickstart that sets Environment Variables in the shell adds `DockerComposeCaseSimilarityHashingKey`.

### Case workflow endpoints on a private address are refused until they are allowed

This is a breaking change. Version 1 called whatever address a case workflow macro or action named. Version 2 sends
those calls through the outbound host policy, which refuses an address that resolves to the machine itself or to a
private range (loopback, `10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16` and the link local range), so a macro that
posts to an internal service stops reaching it after the upgrade. The macro itself still reports that it ran.

Who is affected: a deployment whose macros or actions name an internal host. A macro that names a public address is not
affected.

What to do: list the host in `JUBE_HOOK_ALLOWED_HOSTS`, or its range in `JUBE_HOOK_ALLOWED_CIDRS`, before the first
macro runs. See [Outbound Host Policy](../../Configuration/Administration/OutboundHostPolicy/index.md).

### Hook credential variables are named for their tenant

A release hook, and a response elevation range, can name an Environment Variable whose value is sent as a credential in
a header. The name used to be any `JUBE_HOOK_` followed by capitals, digits and underscores, and was read for every
tenant, which let the administrator of one tenant send another tenant's secret, or the platform's, to a host of their
choosing. The name must now be `JUBE_HOOK_T`, the number of the tenant, an underscore and the name, for example
`JUBE_HOOK_T1_PAYMENTS`, and the variable is read only for the tenant whose number it carries. The reserved prefix
`JUBE_HOOK_ALLOWED_` is refused as before.

Who is affected: a deployment that has exported a `JUBE_HOOK_` variable and named it in a hook or a range. A deployment
that named none is not affected, and nothing supplied names one.

What to do: for each such variable, export it again under the new name, for the tenant's registry number (1 for the
first tenant, which is the only one in a deployment that has never added another), then open the hook or the range and
change the credential variable to the new name. A hook still holding the old name is refused when it is saved, and sends
no credential when it fires. See [Outbound Host Policy](../../Configuration/Administration/OutboundHostPolicy/index.md).

### The cache settings begin with Resp, not Redis

Fourteen settings that name the cache server were renamed from `Redis` to `Resp`, for example `RedisConnectionString` is
now `RespConnectionString`. The former names are still read, so a deployment keeps its cache server, and a warning is
written to the log at start-up for each that is set. They are read in version 2 only.

Who is affected: every deployment that sets any of the fourteen Environment Variables, in a compose file, a Helm values
file, a secret or a service definition. A deployment that set none uses the defaults and is not affected.

What to do: rename each variable in the deployment files to the name in the table on
the [Environment Variables](../../Concepts/EnvironmentVariables/index.md) page, and restart. The start-up log then holds
no warning of this kind. If both a former and a new name are set, the new name is used.

### The retention purge deletes on its first cycle

The infrastructure health metrics purge is on by default (`EnableInfrastructureHealthMetricsPurge`). In version 1 it
removed infrastructure metrics, and it now also removes the records listed on
the [Data Retention and Legal Hold](../../Concepts/Retention/index.md) page, each past its own period: operational logs,
the record of each case search execution and finished queue history after 30 days (`OperationalLogRetentionDays`), the
sanction rescreen results and model drift observations with them, the history of closed cases that are not under legal
hold, the security events (sign in, sign out and tenant switch) and the upload scan events, the process records,
resolved notifications, the activation watcher, the activation and gateway rule counter history, superseded engine
snapshots and the Ask Jooby messages after 2,190 days, six years, the Ask Jooby runs that are evidence of a case after
2,190 days and those that are not after 365 days, the rejected traffic log (`WafAttackRetentionDays`) after 365 days,
and the undo data of case key journal jobs after 90 days. The periods match the defaults in the page and are checked
against it by a test. The first cycle after the upgrade, within a minute of the start, deletes everything already older
than its period, and the deletion cannot be undone.

Who is affected: every deployment whose database holds rows older than those periods, which in practice is every
deployment that has run for longer than 30 days.

What to do: take the backup before the upgrade. Read the log line the engine writes at start-up, which begins
`InfrastructureHealthMetricsPurgeStarter: retention in force` and lists every period. To keep a group for ever set its
variable to 0 before the first start of version 2, for example `OperationalLogRetentionDays=0`; to lengthen or shorten
it set the number of days. A cluster whose database was built before version 2 must run `Jube.Cluster/database.sh`
again, because it grants the purge role the new tables.

### The second factor is enrolled with a code from an administrator

The anonymous route that issued a TOTP secret to anyone who knew a password is closed, because a password thief could
enrol first and lock the owner out. A user is now enrolled with a single use code that an administrator issues, and the
upgrade clears any pending secret that was never confirmed, so nobody keeps a half enrolled secret that was made
earlier.

Who is affected: a deployment that uses the Totp second factor for any user who has not yet confirmed an authenticator.
Users who already confirmed one are not affected.

What to do: for each user who is yet to enrol, an administrator with permission 35 opens Administration, Platform,
Security, Users, the user, and chooses Reset authenticator on the Sign-in tile, which shows the code once; the user
signs in and types it, with the password, to receive their secret. A code works until the user confirms their
authenticator or MfaTotpEnrolmentCodeLifetimeHours (72 unless changed) have passed, and typing it ignores case, spaces
and hyphens. See [Authentication](../../Concepts/Authentication/index.md).

Authenticator set up also has a confirm step. A secret made at set up is pending until the user types the first code
into the sign-in page, which sends it to `POST /api/Authentication/TotpEnrolmentConfirm` and signs them in; until then
the sign-in refuses the secret, as it refuses a wrong code. A client of the sign-in API that set up an authenticator by
sending the first code to `ByUserNamePassword` must call `TotpEnrolmentConfirm` instead. The confirm request is its own
document, `TotpEnrolmentConfirmRequestDto` (`userName`, `password`, `mfa`), and answers 400 with the validation messages
when a field is missing or the code is not six digits. The enrolment code is no longer used up when the secret is
stored: it is cleared when the authenticator is confirmed, so a user who did not finish can start again with the same
code until it expires. Authenticators confirmed before the upgrade are unaffected. A secret that was pending when the
earlier enrolment code migration ran was cleared, and one made since by a code that had already been used is cleared by
the migration that adds `TotpEnrolmentCodeIssuedDate`; those users ask an administrator for a code once. An
administrator's Reset authenticator recovers any user.

### OAuth and OpenID Connect sign in no longer uses a display name

The Jube user name is taken from the claim `preferred_username`, and failing that `upn`, then `email`, then `sub`. The
display name claims, such as `name`, are no longer used, because on a shared identity provider a person who can edit
their display name could sign in as another user, the Administrator included.

Who is affected: a deployment with `OAuthAuthentication` True whose Jube user names equal the display names of the
identity provider, and whose provider sends none of the four claims. Their sign in is refused and recorded in the login
audit as a failure.

What to do: make the identity provider send one of the four claims, and make the Jube user name equal its value,
renaming the Jube user where it differs.

### The notification consumer follows EnableNotification, and EnableCallback is removed

The notification consumer for RabbitMQ was gated on `EnableCallback` and is now gated on `EnableNotification`, as its
documentation said, and the consumer of the `jubeInbound` queue now starts whenever RabbitMQ is configured. Nothing
reads `EnableCallback` any more, so it has been removed from the defaults of the application, from the Helm values and
from the cluster compose files, and a deployment that still sets it is not refused but the value is ignored: HTTP
callbacks are always available and `CallbackTimeout` still sets how long an uncollected one is kept. A node with
`EnableNotification` True, which is the default, therefore consumes the notification queue whatever it has for
`EnableCallback`. The cluster compose file no longer sets `EnableCallback` on jube-jobs, and leaves `EnableNotification`
at its default of True on every role, so every role consumes the notification queue, and the consumers share the queue.

Who is affected: a deployment that sends notifications over AMQP and set `EnableCallback` False on a node to keep that
node from consuming them.

What to do: to keep a role from consuming, set `EnableNotification` to False on it. Setting `EnableCallback` False no
longer does anything, and the line can be deleted from your own compose, Helm or environment files.

### The default Content-Security-Policy allows no inline or evaluated code

The `Content-Security-Policy` that a fresh database began with allowed `'unsafe-inline'` and `'unsafe-eval'` for script
and `'unsafe-inline'` for style, left over from the Razor pages. A fresh database now begins with:

```
default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data: blob:; connect-src 'self'; worker-src 'self' blob:; child-src blob:; font-src 'self' data:; frame-ancestors 'none'; base-uri 'self'; form-action 'self'
```

The client shell carries no inline script and no inline style, the rule and filter editors build their markup without
evaluating code, and charts drawn by the server take their colours from the stylesheet of the page. A migration replaces
the row only where it still holds the default policy, so a deployment that edited the `Content-Security-Policy` row
keeps its own.

Who is affected: a deployment that injects a script or a style into the page through a reverse proxy, and a deployment
that edited the row and so keeps `'unsafe-eval'` or `'unsafe-inline'`.

What to do: serve anything a proxy injects from a file of the same origin. Where the row was edited, replace
`script-src` and `style-src` with `'self'` alone, as nothing in the application needs more. The change takes effect when
the instance restarts, as the headers are read once at startup.

### The application answers only the host names it is given

A request whose `Host` header names a host other than those in `AllowedHosts` is refused with 400 before anything runs.
The default, `localhost;127.0.0.1;[::1]`, answers only the machine itself. The Helm chart allows the host of
`publicUrl`, the ingress host, the names of its services and anything in `allowedHosts`, and its readiness probes send
`Host: localhost`. A request without a `Host` header, as a load balancer's HTTP/1.0 health check sends, is allowed.

Who is affected: every deployment reached by a name other than localhost, through a load balancer, a reverse proxy, an
ingress or a DNS name, outside the Helm chart.

What to do: set `AllowedHosts` to every name users and load balancers reach the application by, separated by semicolons,
for example `jube.example.com;localhost`. In the root compose file set `DockerComposeAllowedHosts`; in the Jube Cluster
compose file replace `CHANGE-ME.yourcorp.com`.
See [Environment Variables](../../Concepts/EnvironmentVariables/index.md).

### The client is served only on its own routes

The server answers the client shell only for a path that is a route of the client, from the `client-routes.json` file
the client build places in `wwwroot` with the rest of the client. The addresses of the version 1 pages are redirected
(302) to the page of the client that replaced them, so a bookmark keeps working: `/Case/Case?CaseId=12` goes to the case
12, `/Visualisation/Visualisation?Guid=...` to that visualisation, and `/Account/Login?RedirectUrl=...` to sign in,
keeping the return address only where it is on the same site. Any other path without a file extension answers a
plain 404. A path that names the API in any disguise (`//api/...`, `/%20/api/...`, `/;/api/...`) answers 404, and a
request whose `X-Original-URL` or `X-Rewrite-URL` header names an API path other than its own answers 400.

Who is affected: a deployment that publishes the client by hand, and links to Razor page addresses, which are
redirected.

What to do: replace old links with the client's routes when convenient. A deployment that publishes the client by hand
must publish `client-routes.json` with it, or every page answers 404. A proxy that sets `X-Original-URL` to the path it
forwards needs no change.

### Reassigning a process task needs permission 18 to hand over the case lock

Reassigning a process task now gives the case lock to the new assignee, through case supervision. That needs permission
18, Read Write Case Workflow, as well as permission 84. Without 18 the task is still reassigned, the lock stays where it
was, and a warning is logged. Before, an unlocked case was locked to the administrator who reassigned it.

Who is affected: an administrator who holds 84 and not 18.

What to do: grant 18 to the roles that reassign process tasks, or accept that the new assignee takes the lock
themselves.

### The demonstration users have no usable password

`Reviewer`, `Supervisor` and `Analyst` used to be created with their user name as their password. A migration replaces
that password, where it is still unchanged, with one that nobody knows and that is expired. A user whose password was
changed is not touched.

Who is affected: a deployment that signs in as one of those three with the user name as the password, including a test
environment.

What to do: sign in as `Administrator`, open Administration, then Platform, then Security, then Users, choose the user
and choose Temporary password on the Sign-in tile. See
the [Manual Testing Guide](../../Developers/Testing/ManualTestingGuide.md).

### HTTP Adaptation validates the certificate by default

`HttpAdaptationValidateSsl` now defaults to True, so the TLS certificate of the endpoint a HTTP Adaptation calls is
checked. A tenant with its own URL uses its own setting, which also defaults to validating.

Who is affected: a deployment that calls an endpoint with a self-signed, expired or mismatched certificate, which now
fails every call.

What to do: install a certificate the host trusts. Only against a development endpoint, set `HttpAdaptationValidateSsl`
to False to return to the version 1 behaviour.

### The Compose stack scans uploads

The default `docker-compose.yml` runs a malware scanner and
has [upload scanning](../../Concepts/UploadScanning/index.html) on. Installations that do not use that file are
unchanged, scanning being off by default.

Who is affected: a Compose deployment. The scanner needs 3 to 4 GiB of memory, and uploaded files are refused until it
has loaded its signatures.

What to do: provide the memory, or set `DockerComposeEnableUploadScan=False`.

### Reporting SQL against renamed tables

The seven cache metric tables that began `Redis` now begin `Resp`: `RespCallCounter`, `RespConnectionEvent`,
`RespConnectionMultiplexerMetric`, `RespMetric`, `RespSentinelEvent`, `RespSentinelStatus` and `RespSlowOperation`, and
a column named for Redis in them was renamed in the same way. The tables whose names began `AdvancedAnalyticsInstance`
or `AdvancedAnalyticsTrainedModel` now begin `AskJoobyAnalyticsInstance` and `AskJoobyAnalyticsTrainedModel`.

Who is affected: a report, a dashboard datasource or a database view that reads those tables by name.

What to do: change the names in the SQL. Datasources and visualisations written in the application are not rewritten for
you.

### Cached payloads move to their own keys

Each cached payload is a string of its own, `Payload:<tenant>:<model>:<entry>`, in place of a field of one hash per
model. A node with `EnableMigration=True` moves them as it starts, whether or not the platform is held, and then waits
for any hold to be released before it starts anything else. Nothing is moved where `RespHsetOffloadToPostgres` is
`True`.

The migration engages the platform hold itself while it moves, waits for up to two minutes for every node that is
reporting to drain, logging what each still has in flight and then carrying on with a warning, moves the invoke
idempotency records described below in the same step, verifies that no payload or idempotency hash of a model is left,
and releases the hold it engaged. A hold that was already engaged is used and left for whoever engaged it to release. A
failure leaves the platform held: correct the cause and start the node again, and it carries on from where it stopped.
Do not release the hold until the migration has completed. A node of an older build must be stopped before the upgrade,
because neither the migration nor the hold can tell that it is there.

Invoke idempotency records move in the same way, in the same migration and under the same hold, after the payloads: each
is a string of its own, `InvokeIdempotency:<tenant>:<model>:<request hash>` and
`InvokeIdempotencyKey:<tenant>:<model>:<key hash>`, in place of a field of one of two hashes per model, and an older
build does not see them. They keep no expiry, as before, so a request received before the upgrade is still refused as a
repeat after it.

To plan the hold, these are rough timings of the payload move by the number of records in one hash, with records of 300
bytes on one test machine:

| Records in one hash | Time             | Basis     |
|---------------------|------------------|-----------|
| 1 million           | about 4 seconds  | Measured  |
| 10 million          | about 83 seconds | Measured  |
| 37 million          | about 15 minutes | Projected |
| 110 million         | about 2 hours    | Projected |

The move slows as a hash empties, so the time grows faster than the number of records. Each model has its own payload
hash. The times are for 1,000 records a scan; a Resp server started with `--object-scan-count-limit 10000` should be
quicker.

Some servers, Garnet among them, refuse a single response over 2 GB. The move reads up to 10,000 records at a time, so
it fails where records average more than about 200 KB. Nothing is lost, the migration is not recorded and the platform
stays held. After the move an older build cannot read the cache without a restore.

### Visualisation access is held at the visualisation only

Roles are allocated to a visualisation and to nothing beneath it. Whoever holds a role allocated to a visualisation sees
every active tile and parameter of it, and can run every tile. In version 1 a tile or a parameter could also carry roles
of its own, and a user needed a role on both. Those allocations are no longer read, so upgrading can widen access within
a visualisation's own roles: a tile or parameter that was allocated to fewer roles than its visualisation becomes
visible to all of the visualisation's roles.

A visualisation with no live allocation (none at all, only deleted ones, or only allocations to deleted roles) is
visible to nobody but a user of the landlord tenant, who can open it and allocate a role in its Settings. Ask Jooby
follows the same rule; in version 1 it treated a visualisation with no allocation as open to every user of the tenant.

Who is affected: a deployment that allocated a tile or a parameter to fewer roles than its visualisation, and one with
visualisations that have no live allocation.

What to do: before upgrading, list the tiles and parameters that would be widened, and move any whose audience must stay
narrower to a visualisation of its own allocated to the narrower roles:

```sql
WITH live_registry_role AS (
    SELECT g."VisualisationRegistryGuid", g."RoleRegistryGuid"
    FROM "VisualisationRegistryRole" g
    JOIN "RoleRegistry" r ON r."Guid" = g."RoleRegistryGuid" AND coalesce(r."Deleted", 0) = 0
    WHERE coalesce(g."Deleted", 0) = 0
), child AS (
    SELECT 'Datasource' AS "Kind", v."Id" AS "VisualisationRegistryId", v."Name" AS "Visualisation",
           d."Id", d."Name", v."Guid" AS "RegistryGuid", d."Guid" AS "ChildGuid"
    FROM "VisualisationRegistryDatasource" d
    JOIN "VisualisationRegistry" v ON v."Id" = d."VisualisationRegistryId" AND coalesce(v."Deleted", 0) = 0
    WHERE coalesce(d."Deleted", 0) = 0
    UNION ALL
    SELECT 'Parameter', v."Id", v."Name", p."Id", p."Name", v."Guid", p."Guid"
    FROM "VisualisationRegistryParameter" p
    JOIN "VisualisationRegistry" v ON v."Id" = p."VisualisationRegistryId" AND coalesce(v."Deleted", 0) = 0
    WHERE coalesce(p."Deleted", 0) = 0
), child_role AS (
    SELECT g."VisualisationRegistryDatasourceGuid" AS "ChildGuid", g."RoleRegistryGuid"
    FROM "VisualisationRegistryDatasourceRole" g
    JOIN "RoleRegistry" r ON r."Guid" = g."RoleRegistryGuid" AND coalesce(r."Deleted", 0) = 0
    WHERE coalesce(g."Deleted", 0) = 0
    UNION
    SELECT g."VisualisationRegistryParameterGuid", g."RoleRegistryGuid"
    FROM "VisualisationRegistryParameterRole" g
    JOIN "RoleRegistry" r ON r."Guid" = g."RoleRegistryGuid" AND coalesce(r."Deleted", 0) = 0
    WHERE coalesce(g."Deleted", 0) = 0
)
SELECT c."Kind", c."VisualisationRegistryId", c."Visualisation", c."Id", c."Name"
FROM child c
WHERE EXISTS (SELECT 1 FROM live_registry_role lr
              WHERE lr."VisualisationRegistryGuid" = c."RegistryGuid"
                AND NOT EXISTS (SELECT 1 FROM child_role cr
                                WHERE cr."ChildGuid" = c."ChildGuid" AND cr."RoleRegistryGuid" = lr."RoleRegistryGuid"))
ORDER BY c."VisualisationRegistryId", c."Kind", c."Id";
```

Each row is a tile or parameter that some role of its visualisation could not see in version 1 and will see in
version 2. After upgrading, allocate a role to any visualisation that should not be left to landlord users alone.

The tables `VisualisationRegistryDatasourceRole` and `VisualisationRegistryParameterRole` stay in an upgraded database
with their rows, and nothing reads or writes them, so the query above can still be run after upgrading. A new database
does not have them.

## Database administration

### The preflight

`Jube.CLI -upf -cs "<connection string>"` reads the database without writing to it and prints what the upgrade will
meet: the row counts that set how long it runs, activation rules with a fractional response elevation or a notification,
case workflow forms, displays and XPaths written for version 1, case workflows keyed on a field that is not an archive
key, visualisation datasources whose SQL names a table version 2 renames, and rule scripts that do not compile with the
rule wrapper of version 2, which the engine will not load until they are corrected. A line marked Refused stops the
upgrade: PostgreSQL below 16, a missing `pg_stat_statements`, `vector` or `pg_trgm` extension, or a permission
identifier the upgrade inserts that a version 1 database already uses. It exits 0 when nothing refuses, 1 when something
does and 2 when it cannot read the database. See [CLI](../../Concepts/CLI/Concepts/index.md).

The node that migrates runs the same checks before it migrates, and does not start when one refuses, so nothing has
changed when it stops.

### Nodes that start together

Only one node is meant to migrate, and `EnableMigration` is True unless it is set, so set it to False on every other
node. Only one node migrates at a time in any case. The migrating node takes a PostgreSQL advisory lock for the length
of the migration, so a second node started with `EnableMigration=True` waits for the first and then finds nothing left
to do. A node that does not migrate waits at start until the database records the newest migration it was built with,
logging that it waits, and then waits for the [platform hold](../../Configuration/Administration/PlatformHold/index.md)
to be released, so it never serves against a schema that is half upgraded. The node that migrates does not wait for the
hold before it migrates: it migrates whether or not the platform is held, and then waits for the release before it
starts anything else. The wait polls every `PlatformHoldPollMilliseconds`; 0 or less turns both waits off.

### What the upgrade leaves alone on a database in use

A database is in use when it holds an archive row or a case, a model other than the example model and its demonstration
copy, a second tenant, or a user other than `Administrator`. The upgrade decides this once, at the start of its seeds,
and records the answer and its reason in `SeedProvenance` under the unit `jube-seed:Install` (target 1 for a fresh
installation, 3 for a database in use), so a later start reads the same answer.

On a database in use the upgrade adds the catalogues (default visualisations, roles, processes, working calendars,
permissions) and adds configuration only to the example model where it is live and as shipped. It does not recreate an
example model that was deleted, does not make a demonstration copy of one that was edited, and adds no demonstration
users, transactions, cases, conversations, queue history or other work. Each unit it skipped is recorded as not applied,
with the reason. A fresh installation receives the whole demonstration as before.

What to do: nothing. To see the decision, read the `SeedProvenance` rows whose `TableName` is `SeedUnit`.

### The application schema

A new database holds the application in the schema `jube`. A database that holds it in `public` keeps working as it is,
with or without `Search Path=jube,public` in the connection strings, because Jube finds the schema that holds the
`VersionInfo` table, and doing nothing is a supported choice.

Jube refuses to start, naming the problem and without changing the database, when the schema that holds `VersionInfo` is
not the current schema of a connection string, when `VersionInfo` exists in more than one schema, or when the connection
strings resolve to different schemas.

### Moving a database from public to jube

This is a hand-run step, never part of a migration. The script
[`RenamePublicSchemaToJube.sql`](RenamePublicSchemaToJube.sql) renames the schema `public` to `jube`, creates a new empty
`public`, moves the extensions into it, revokes the rights of `PUBLIC` on `jube` and sets the `search_path` of the roles
`jube_app`, `jube_reporting`, `jube_migration` and `jube_purge`. It runs in one transaction, and it changes nothing when
it refuses: when `public."VersionInfo"` does not exist, when the schema `jube` already exists, or when `public` holds
views, functions, operators, types or domains that no extension owns, or tables with a different owner from
`VersionInfo`.

1. Take a backup, and stop every Jube node and every other writer of the database.
2. Run the script as a superuser:

   ```bash
   psql -h <host> -U postgres -d <database> -f RenamePublicSchemaToJube.sql
   ```

3. Read the notices, which count the stored SQL rows that name `public.`. Where Jube rewrites a statement before running
   it (case SQL, form validator and checklist SQL, and Datasources held to the table allow-list), `public.` is read as
   the application schema. A statement that is run as written, which includes a Datasource that is not held to the
   allow-list, has to be edited to drop `public.`.
4. A role of your own that reaches the tables only through the rights of `PUBLIC` needs `GRANT USAGE ON SCHEMA jube`,
   and one whose `search_path` is `public` needs it set to `jube, public`.
5. Add `Search Path=jube,public` to every Jube connection string before starting a node. A node started without it
   refuses.

### The process engine's schema

Processes keep their engine tables in the schema `fluxnova`, which a migration creates; on a cluster `database.sh`
creates the account `fluxnova` that owns it. A database whose engine tables are in a schema named `jubeprocess` has them
under the old name. What to do: with the engine stopped, run as a superuser:

```sql
ALTER SCHEMA jubeprocess RENAME TO fluxnova;
```

If a migration has already created an empty schema `fluxnova`, drop that empty schema first with
`DROP SCHEMA fluxnova;`, which refuses when the schema holds anything. On a cluster, where the engine connects as the
account `fluxnova`, the schema and the engine's tables and sequences also have to belong to it:

```sql
ALTER SCHEMA fluxnova OWNER TO fluxnova;

DO $$
DECLARE
    relation record;
BEGIN
    FOR relation IN
        SELECT c.relname, c.relkind FROM pg_class c
        WHERE c.relnamespace = 'fluxnova'::regnamespace AND c.relkind IN ('r', 'p', 'S')
        ORDER BY c.relkind = 'S'
    LOOP
        EXECUTE format('ALTER TABLE fluxnova.%I OWNER TO fluxnova', relation.relname);
    END LOOP;
END
$$;
```

### Archive Key history

The upgrade carries a migration that walks the whole of the Archive table once, and the application does not start until
it has finished. It is the reason an upgrade to version 2 can take far longer than a normal start.

What it does, in order:

1. Creates the ArchiveKeyReindex table, which records for each field flagged Archive Key whether its history has been
   written, with the counts of the walk.
2. Builds, for each Archive Key lookup index that is not filtered on live rows, a filtered one beside it under the same
   name ending in `_Partial`. The unfiltered one is left in place.
3. Moves the keys of TTL Counters to their own stage of processing, 13, so that they can no longer be confused with an
   Abstraction Rule of the same name.
4. Marks duplicate keys as deleted, keeping the oldest, and builds the unique index IX_ArchiveKey_Entry_Kind_Key. Where
   the build meets a duplicate it marks them again and builds once more, and stops with a message saying so when it
   meets one a second time.
5. Looks for indexes on the Archive table that read a field of the payload, and switches Archive Key on for the field
   each one covers, in every model that has a Request XPath of that name, or failing that an Inline Function of that
   name, without a new version and without an approval. A name that matches neither is left alone. Every index found is
   left in place.
6. Writes the Archive Key of every field flagged Archive Key in an active model, for every transaction already archived
   up to the newest Archive identity at the start (the fields of a model that is not active are not walked), reading the
   archived JSON, 10,000 transactions at a time, each batch committed as it goes. A value that cannot be cast to the
   type of the field is counted and skipped, and a key that was already there is corrected if it differs from the
   archived value. Each field ends Indexed, with its counts and a check of a sample of its keys against the archived
   JSON.

What to expect:

* It cannot be skipped. Nothing else writes the history of a field that was flagged before the upgrade.
* It writes its progress to the application log, with the Archive identity it has reached, at least every ten seconds
  while it walks. An index build writes the line that announces it and nothing more until it ends, and a build that took
  hours is one line, which `pg_stat_progress_create_index` shows the progress of.
* It can be interrupted. Start the application again and it continues from the last committed batch: nothing is written
  twice, and every step is safe to repeat. An index build that was interrupted leaves an invalid index, which the next
  start rebuilds with `REINDEX INDEX CONCURRENTLY`. A build waits for every transaction that was open when it began, so
  a session left idle in a transaction holds it up.
* Its duration is driven by the number of rows in Archive, by the number of fields flagged Archive Key, and by the
  number of ArchiveKey rows to deduplicate and index. Archive is read once whatever the number of fields, and an empty
  Archive or ArchiveKey is passed in moments. Allow for hours rather than minutes on an installation of hundreds of
  millions of transactions, and give the migration role plenty of maintenance_work_mem for the index builds.
* It needs PostgreSQL 16 or later, and disk for the filtered ArchiveKey indexes it builds beside the existing ones.
* Every other node must be stopped while it runs, because a node that is still archiving transactions can write a
  duplicate key that stops the unique index from being built. It fails with a message saying so, and resumes when
  started again.
* It turns Archive Key on for the fields that had an index on Archive. A field that you would rather not keep as an
  Archive Key must be switched off, and approved, after the upgrade.
* It removes no index. An index on Archive, or an unfiltered ArchiveKey index with a filtered one beside it, stays until
  a database administrator removes it directly in the database.

### Tables no longer read

`VisualisationRegistryDatasourceRole` and `VisualisationRegistryParameterRole` are not created in a new database. A
database upgraded from version 1 keeps both tables and their rows, but nothing reads or writes them, and no migration
drops them. A database administrator may keep them as a record of the version 1 allocations, and drop them by hand once
they are no longer wanted.

### Indexes

The migration Build Indexes Concurrently builds 131 indexes after the Archive Key history is written, one after another
with `CREATE INDEX CONCURRENTLY IF NOT EXISTS`, so writers are not blocked: most are on a `CreatedDate`, an `ImportId`
or a foreign key of a table the upgrade changes. It announces each as it starts, takes a build left invalid by an
interruption and rebuilds it, and skips an index that is already there. The build of a table waits for every transaction
open when it began, so stop the nodes of the older build, and allow for disk for the new indexes and the write-ahead log
they produce. The index of held payments on `Archive` reads every row of `Archive`, and the foreign key index on
`ArchiveKey` reads every row of `ArchiveKey`.

No upgrade step drops an index on `Archive` or `ArchiveKey`. Archive Key upgrade builds filtered lookups beside any
unfiltered ones, and every index it found on the `Archive` table stays. Once
the [Archive Keys](../../Configuration/Administration/ArchiveKeys/index.md) view of a model shows a valid filtered index
beside an unfiltered one, a database administrator may remove the unfiltered one, and any index on `Archive` that is no
longer wanted, with `DROP INDEX CONCURRENTLY`. See [Archive Keys and Indexing](../../Navigation/ArchiveKey/index.md).

### Unique names and role grants

Some migrations tighten integrity by adding unique indexes, and repair existing data first so that the index can be
created:

* Names that must be unique among live (not logically deleted) rows, compared without regard to case, are enforced by
  the database: a User name across the whole instance, a Case Workflow name within its Model, a Case Workflow Action,
  Display or Filter name within its Case Workflow, a Visualisation Registry name within its tenant and a Visualisation
  Datasource or Parameter name within its Visualisation Registry. A row that duplicates an earlier one is renamed by
  appending ` [dup Id]` (the Id of the row), so nothing is deleted and the row can be found and corrected afterwards.
* A Role can be granted to an entity only once. On the Role Allocation tables a repeated live grant is logically
  deleted, keeping the earliest, with `DeletedUser` set to `Migration`.
* `UserRegistry` gains a `TokensValidFrom` column, used for session revocation
  (see [Authentication](../../Concepts/Authentication/index.md)).

Where the data matters, run the migration against a copy first and look at the rows renamed with ` [dup ` in their name,
since the migration takes the place of a person deciding which duplicate to keep.

## Changes in behaviour

### Per-rule notifications are carried onto the range of their level, or still sent by the rule

In version 2 a notification is set on a response elevation range. For each model the upgrade carries a rule's
notification (channel, destination, subject and body) onto the range of the level the rule elevates to, where exactly
one active rule at that level had a notification and the range had none, records the range on the rule, and logs a
notice naming each rule it carried. The ranges are made from the rules as they are now and from their approved versions,
so a level that only an approved version reaches also has its range.

A rule whose notification was not carried, because two or more rules at its level had one or because the rule did not
elevate the response, keeps sending its own notification each time it activates, as it did in version 1: through the
same queue or AMQP exchange, under `EnableNotification`, once per activation, and not when the rule is suppressed or a
replay does not run range actions. The notice says which rules these are. Such a rule stops sending its own notification
once it is saved in version 2, because the rule's page has no notification fields.

Response elevations become whole levels. A fractional elevation is rounded half up, so 2.5 becomes 3, and
the [preflight](#the-preflight) lists every rule it reaches before anything changes.

Activation rules are still taken in order of their Priority, then by response elevation, case workflow and case status
priority, as in version 1. Where two rules are equal on all of these, version 1 left their order to the database, so
which rule's response content won could differ from one load to the next. Version 2 settles such a tie by taking a rule
with a notification first and then by name. A model whose rules have distinct priorities behaves exactly as before; give
rules distinct priorities where the order between them matters.

What to do: read the notices, and for each rule that still sends its own notification decide whether to move it onto the
range of its level, as described on
the [Response Elevation Ranges](../../Configuration/Models/ResponseElevationRanges/index.md) page. A range notifies when
the highest level a transaction reaches resolves to it, where the rule notified whenever it activated, so a rule moved
onto a range beneath a higher level then notifies only when no higher range is reached.

### The response elevation limit counter no longer includes Gateway Rule reductions

In version 1 the `ResponseElevationLimit` column of `EntityAnalysisModelProcessingCounter` counted two things together:
transactions withheld by the response elevation limit of the model, and elevations reduced to the maximum of a Gateway
Rule. In version 2 it counts the first only, and the second is counted in `ResponseElevationValueGatewayLimit`, shown on
the Performance page as Gateway Rule Limit. Rows written by version 1 are left as they are, so a chart or alert across
the upgrade sees `ResponseElevationLimit` fall on a model whose Gateway Rules reduce elevations.

What to do: a report or alert that means every limit reached adds the two columns together.

### A repeated request is processed again unless it carries an Idempotency-Key

Version 1 processed every request it was sent. Version 2 recognises a retry only when the client sends the standard
`Idempotency-Key` header: a request with the header whose body is the same as one already received is answered with the
original response or 409, and a request without it is processed every time, as before. Requests from AMQP and the
inbound queue carry no key and are processed each time they are delivered.

Who is affected: clients that want a retry recognised. What to do: send `Idempotency-Key` on each request, as described
on [Invoke Idempotency](../../Concepts/API/InvokeIdempotency/index.md).

### The process runs in UTC, and a payload date without a zone is still read in the server's zone

Version 2 runs every process in UTC, so that timestamps are stored and compared in UTC whatever the server's zone. A
date in a payload that carries no zone (`2026-12-01T10:26:00`) is still read as version 1 read it: with
`AssumeLocalDateInPayloadExtraction` at its default of True, in the zone the server was set to when the process started,
and converted to UTC; with it False, as UTC. A date with a zone or `Z` is read as it says. Reference dates, and the time
windows of abstraction rules and TTL counters that hang on them, are therefore the same after the upgrade as before. A
coder rule or inline script that reads `DateTime.Now` gets the time in UTC, where version 1 gave the server's local
time.

Who is affected: servers not set to UTC (containers are set to UTC). What to do: nothing for payloads; check any script
that reads `DateTime.Now` and use `DateTime.UtcNow` or a payload date instead.

### Case workflow forms and displays written for version 1

The upgrade marks each form and display whose markup was written for version 1, and the case page reads such markup as
version 1 did: the inputs by their `id`, `style` attributes and the other markup version 1 accepted. A marked form or
display can be saved unchanged; a change to it must be written in the template language of version 2, and saving a
change in version 1 markup is refused with a message that says so. A form or display written in version 2 is not marked.

Who is affected: case workflows with forms or displays. What to do: nothing until one is to be changed; then rewrite it
in the language described on the form and display pages.

### Case workflow XPaths and the journal of a key that is not an archive key

A case workflow XPath saved by version 1 names a path in the payload and not one of the sources version 2 offers. Such a
row is shown as Source not named on its page and is read as version 1 read it, including a nested path and `Drill`, so
the extraction list of a case holds every field it held. Saving the row chooses a source.

The case key journal finds the transactions of a case through the archive key index. Where the key of a case workflow is
not a field marked Archive Key, the journal finds them as version 1 did, by scanning the stored transactions of the
model within the window, shows at most 1000 rows, and says so above the journal.

What to do: mark the case key Archive Key on the model where the journal is used often, so it is read from the index.

### Sanctions sources and duplicate archive keys

The upgrade adds the source US Restricted Parties, switched on, where no source of that name or address exists. Where
the sanctions loader runs, it downloads the file from
`https://github.com/Mattbusel/us-restricted-parties/releases/latest/download/all.csv`, which a third party compiles, and
the names in it are screened like those of any other source. Set Enable HTTP Location to 0 on the source before the
loader runs if the host cannot reach that address or the source is not wanted; see
the [Sanctions Loader](../../Configuration/Sanctions/SanctionsLoader/index.md). The upgrade also rewrites the hash of
every sanction entry that has a source as a SHA-256 of the source, the element value and the reference.

The address of the United Kingdom list is moved to its new location only where it is still the address version 1
shipped, and its stock column mapping is corrected only where the address is the new one; an address or mapping a client
changed is left alone. Where the archive held the same key twice for one transaction, the upgrade logically deletes the
extra row, so the new unique index can be built; nothing is physically deleted.

### Approvals keep the count version 1 required

Each approval that already exists records the number of approvers version 1 required for it, read from
`ApprovalsRequired` (a value below 1 counts as 1), so a record that was approved before the upgrade stays approved after
it, whatever the setting becomes.

### New permissions on an existing role

Permissions new in version 2 are granted to every role named Administrator and to every role that holds every permission
of version 1 (except 27 and 41, which a role made in version 1 need not hold). Every role named Administrator also
receives 18, Read Write Case Workflow. Other roles receive only what follows from a permission they already hold: 71 to
every role holding 18, and 73 and 74 to every role holding 26. Permissions 42 and 43, the OpenTelemetry log counter and
exclude permissions, are renamed as deleted with no effect, because those pages are for the landlord only.

### Jobs that write to open cases

Case risk, quality sampling (at 5%), case similarity and the network graph are on by default. They write events and risk
scores to cases that are open at the upgrade, and the risk can change the order of the case queue. Switch any of them
off in the environment variables if the queue must keep its version 1 order.

### Hardening that changes behaviour

Besides the entries under Needs action: `GET /api/Invoke/Sanction` needs permission 29 and is rate limited; tagging an
archive entry needs a user in the tenant; an API key is refused when its user is locked or inactive; sign in and keys
are refused for a tenant that is not active (a landlord tenant always is); HTTP Adaptations are skipped when the
endpoint is not a plain path; exhaustive scores are clipped at a z-score of 5; removing a file and entering a form
respect the case lock; and a task can be reassigned only to an eligible analyst.

### The greater operator of a stored filter

In version 1 `greater` in a case workflow filter or a search built with the filter builder compared with `>=`. Version 2
compares with `>`, as the label says, for filters saved before and after the upgrade. The Dictionary, HTTP Adaptation
and activation paths of the builder, which matched nothing in version 1, now match.

What to do: where a stored filter relied on the equal value being included, change it to `greater or equal`.

### Export packages of version 1 can still be imported

The `.jemp` file written by version 2 has a new layout and cannot be read by version 1. A file written by version 1, or
an earlier one, is still read by this one.

What to do: to import such a file set `PreservationSalt` to the value of the deployment that exported it, where it had
one, and enter the file's password. `JempFileLegacyEncryptionFallback` is True by default and lets the earliest files,
which used a fixed initialisation vector, be read too. A file exported now needs neither. Allocations of roles to
individual tiles and parameters in such a file are ignored on import: access follows the allocations of the
visualisation. See [Preservation](../../Configuration/Preservation/index.md).

### Visualisation parameter names are stored as their SQL token

A parameter's name is the token a tile's SQL uses after `@`. Version 2 stores the name in that form: when a parameter is
saved, each character other than a letter, a digit or `_` becomes `_`, surrounding spaces are dropped, and a name that
starts with a digit gains a leading `_`. `From Date` is saved as `From_Date`, which is the token its tiles already used,
because version 1 read a space as `_` when a tile ran. A name with a hyphen, a dot or a quote could never be used in SQL
in version 1; it is now saved in a form that can. Letters of any alphabet are kept, and so are combining marks that
follow a letter, such as the vowel signs of Devanagari, Tamil and Thai.

Two names that differ only in those characters (`From Date` and `From_Date`) are the same token, so a parameter can no
longer be saved with a name whose token another parameter of the same visualisation already has. Changing a parameter's
name now rewrites `@` and the old token to the new one in the SQL of every tile of the visualisation, in the same save;
it is refused, naming the tile, when a locked tile uses the old token or a tile already uses the new one without
declaring it. A parameter's name in an export package is saved in the same form on import, so a version 1 package
holding two parameters of one visualisation whose names give the same token, such as `a b` and `a_b`, is refused on
import as a duplicate, and nothing from that package is written.

The upgrade stores the parameter names already in the database in the same form,
as [described below](#the-upgrade-stores-the-names-already-in-the-database-as-their-tokens), so a tile that used
`@from_date` for a parameter named `From Date` keeps running. Where two parameters of one visualisation give the same
token, the one that already is the token keeps it, otherwise the lower Id does, and the other is renamed with a suffix;
a tile's SQL that names the token binds to the first.

What to do: nothing for the database. Before exporting a package from version 1 for import into version 2, rename one of
any two parameters of a visualisation whose names differ only in characters other than letters, digits and `_`, and
change the tiles that use it.

### Request field names are stored as their rule code token

The Name of a Request XPath is the word rule code uses after `Payload.`. Version 2 stores it in that form when the field
is saved: each character other than a letter, a digit or `_` becomes `_`, surrounding spaces are dropped, and a name
that starts with a digit gains a leading `_`. `Txn Amount` is saved as `Txn_Amount`, which is the name the engine
already gave it, because version 1 read a space as `_` when a model loaded. The fields that name a request field are
stored the same way when their record is saved: the Search Key of an Abstraction Rule, the Data Name and Data Value of a
TTL Counter, the Multi Part String Data Name of a Sanction, the Data Name of a Dictionary, the request field of a Graph
Recall or a Svirfd entry, and the Source Field of a Release Hook. The same fields are escaped when an export package is
imported. Two request fields of one model whose names give the same token, such as `Txn Amount` and `Txn-Amount`, can no
longer both be saved.

The upgrade stores the names already in the database in the same form,
as [described below](#the-upgrade-stores-the-names-already-in-the-database-as-their-tokens), the request fields and
every field that names one, so the rule builder, the Svirfd check of an IP field and the history simulation of an
Abstraction Rule agree with the engine without any record being saved again. The engine goes on reading a space as `_`
when it loads a model, which leaves a name that already is a token unchanged. The Source Field of a Release Hook was
accepted with a space, a dot, a colon or a hyphen in version 1 and never matched a payload field with one of those
characters; it is now saved in the form that matches.

What to do: nothing, unless a request field's name holds a character other than a space that rule code could not use, in
which case the upgrade has given it its token and the rules that refer to it, which are not rewritten, must be changed
to use it.

### Names of model rules and entities are stored as their token

The Name of an Abstraction Rule, Abstraction Calculation, Activation Rule, Inline Function, Tag, TTL Counter, Sanction,
HTTP Adaptation, List, Dictionary or Exhaustive Adaptation, and the name given to a trained model of AskJooby Analytics,
is the word rule code uses after its root, such as `Abstraction.` or `TTLCounter.`, and the key under which the value is
written to the archive and the response. Version 2 stores each in that form when it is saved: each character other than
a letter, a digit or `_` becomes `_`, surrounding spaces are dropped, and a name that starts with a digit gains a
leading `_`. `Declines in 24 hours` is saved as `Declines_in_24_hours`, which is the name the engine already gave it,
because version 1 read a space as `_` when a model loaded. The same names are escaped when an export package is
imported. Two records of one kind in one model whose names give the same token, such as `High Value` and `High-Value`,
can no longer both be saved. Import does not check for this, so a version 1 package that holds two such records arrives
with both under the same name.

A name with a character other than a space, such as a hyphen or a full stop, could not be used in rule code in version
1, and was written to the response with that character. It is now saved with `_` in its place, so the key in the
response and the archive changes from the next save of the record, and a reader of the response that looked for the old
key must look for the new one. The names of Gateway Rules and of the model itself are labels, not tokens, and are still
stored as typed, with one exception: the upgrade renames the seeded gateway rule of the example model,
`CurrencyAmountAllGreaterThan0.`, to `CurrencyAmountAllGreaterThan0_`, so that its name is a token like every other
seeded name.

The upgrade stores the names already in the database in the same form,
as [described below](#the-upgrade-stores-the-names-already-in-the-database-as-their-tokens), so the rule builder and the
exhaustive training read the token without any record being saved again. The engine goes on reading a space as `_` when
it loads a model, which leaves a name that already is a token unchanged. Two records of one kind in one model that give
the same token are renamed by the upgrade rather than refused, as described there.

What to do: nothing, unless a name holds a character other than a space, in which case the upgrade has given it its
token: change the rules that refer to it, which are not rewritten, and any reader of the response that uses the old key.
Before exporting a package from version 1 for import into version 2, rename one of any two records of one kind in a
model whose names differ only in characters other than letters, digits and `_`.

### Graph Recall and Svirfd names are stored as their token

The Name of a Graph Recall entity or a Svirfd entry is the word rule code uses after `Graph.` or `Svirfd.`, and the key
under which its values are written to the response and the archive. Version 1 refused a name that was not letters and
digits starting with a letter. Version 2 no longer refuses it and stores it as its token when it is saved: each
character other than a letter, a digit or `_` becomes `_`, surrounding spaces are dropped, and a name that starts with a
digit gains a leading `_`. `Payee Account` is saved as `Payee_Account`. A name may now hold `_` and letters of any
alphabet. The Paired with name of a Graph Recall, which names another Graph Recall entity of the model, is stored the
same way. The same names are escaped when an export package is imported. Two entities of one model whose names give the
same token can no longer both be saved.

Every name saved by version 1 is already its own token, so the upgrade changes none of them and no rule and no reader of
the response is affected. The fields of these entities that name a request field are rewritten like the others,
as [described below](#the-upgrade-stores-the-names-already-in-the-database-as-their-tokens).

What to do: nothing.

### The keys of an Activation Rule are stored as the token of the request field

The Override Key, the Case Key and the Response Elevation Key of an Activation Rule name a request field, an Inline
Function or a string property of an Inline Script, whose value is read from the payload of the transaction. The engine
keys the payload by the token of each name, so in version 1 a key typed with a space, such as `Account Id`, never
matched: a case fell back to the entity's own identifier, the Activation Watcher message had no key value, and an
override bound to that key was never admitted. Version 2 stores each key as its token when the rule is saved and when an
export package is imported, so `Account Id` is saved as `Account_Id` and matches.

The upgrade stores the keys already in the database in the same form,
as [described below](#the-upgrade-stores-the-names-already-in-the-database-as-their-tokens), the request field it names
included, so a rule whose key held a space now matches the field without being saved again.

What to do: nothing, unless an Activation Rule's key holds a space or another character that is not a letter, a digit or
`_`, in which case expect cases from that rule to be keyed by the field's value from the upgrade onward.

### The name of a Case Workflow XPath is stored as its token

The Name of a Case Workflow XPath is the column heading of the case, and also the key of the field in the rows of the
Case Key Journal and the word a case search uses before `:` or `=`, as in `Merchant_name:Acme`. Version 2 stores it in
that form when it is saved and when an export package is imported: each character other than a letter, a digit or `_`
becomes `_`, surrounding spaces are dropped, and a name that starts with a digit gains a leading `_`. `Merchant name` is
saved as `Merchant_name`. Two extractions of one case workflow whose names give the same token can no longer both be
saved.

The upgrade stores the names already in the database in the same form,
as [described below](#the-upgrade-stores-the-names-already-in-the-database-as-their-tokens). A name with a space could
not be searched by name in version 1, because the search reads a space as the end of the word. A saved case search that
uses `name:value` with the old name is not rewritten.

What to do: nothing, unless an extraction's name holds a character that is not a letter, a digit or `_`, in which case
expect its column heading to show `_` in its place after the upgrade, and search for it by the new name.

### The key of an override and of a suppression is stored as the token of the request field

The Override Key of an Override, of an Activation Rule Override and of a case's suppression names a request field
flagged Enable Override. The engine finds the override by the token of the field's name, so in version 1 an override
whose key was typed with a space, such as `Account Id`, was stored but never applied. Version 2 stores the key as its
token when the override or the suppression is saved, whether from the Overrides page, a case or Ask Jooby, so
`Account Id` is saved as `Account_Id` and applies. The key that finds an override to switch off or to change its expiry
is read the same way.

The upgrade stores the keys already in the database in the same form,
as [described below](#the-upgrade-stores-the-names-already-in-the-database-as-their-tokens), so an override stored with
a space in its key, which never applied in version 1, applies after the upgrade, and a suppression that names a request
field is found by the field's token.

What to do: review the overrides of a request field whose name held a character other than a letter, a digit or `_`; any
that was stored but never applied is now in force, and can be deleted from the Overrides page if it is not wanted.

### The upgrade stores the names already in the database as their tokens

A database upgraded in place is rewritten once, by a data migration that runs before the example model is seeded, so no
record has to be saved again for its name to agree with the form version 2 writes. It changes no schema and drops
nothing. It rewrites with the same escape the application uses, applied to the live and the soft-deleted rows alike:

* the Name of a Request XPath, Abstraction Rule, Abstraction Calculation, Activation Rule, Inline Function, Tag, TTL
  Counter, Sanction, HTTP Adaptation, List, Dictionary, Exhaustive Adaptation, Graph Recall, Svirfd, Case Workflow
  XPath, visualisation Parameter and the trained models of AskJooby Analytics;
* the fields that name another name: the Search Key of an Abstraction Rule, the Override Key, Case Key and Response
  Elevation Key of an Activation Rule, the Data Name and Data Value of a TTL Counter, the Multi Part String Data Name of
  a Sanction, the Data Name of a Dictionary, the request field and Paired with name of a Graph Recall, the request field
  of a Svirfd entry, the Source Field of a Release Hook, and the Override Key of an Override, an Activation Rule
  Override and a case suppression.

Rule code, builder rules, the SQL of tiles and saved case searches are not rewritten, and nor are the earlier versions
held in the approval history of a record.

Where two live records of one kind in one scope (the model, the case workflow, the visualisation or the tenant) give the
same token, the upgrade does not stop. A record whose name already is the token keeps it; otherwise the record with the
lowest Id takes the token, and every later one is renamed with its Id appended: `Txn Amount` and `Txn-Amount`, with Ids
5 and 9, become `Txn_Amount` and `Txn_Amount__dup_9_`, which is the suffix ` [dup 9]` escaped. Where the kind has a
unique index on the name, the comparison ignores case, so the index cannot be violated. A soft-deleted row takes its
token without being compared with any other row. The upgrade records how many names it rewrote and how many it renamed,
never the names.

The seeded gateway rule of the example model, `CurrencyAmountAllGreaterThan0.`, is renamed
`CurrencyAmountAllGreaterThan0_` in the same step, which is the name the seeds now look for, so the seeds find the rule
that is there and add no second one. Running the upgrade again changes nothing.

What to do: after the upgrade, search the response and the rules for any name that held a character other than a space,
which changed, and look for the suffix `__dup_` in the names of a model if two records of a kind were meant to be one.

### The properties of an inline script must be tokens

The archive key of an Inline Script property is its name as a token. A property named in the code of a script is not
rewritten by the upgrade, because rules refer to it by that name. A name of letters, digits and `_` is already a token
and keeps its key. A name that holds anything else, such as a connector punctuation other than `_`, a letter number, a
formatting character or a letter outside the Basic Multilingual Plane, would be keyed under another name, and its
Archive Key history would need the existing reindex. Attaching a script with such a property to a model is now refused,
naming the property; a registration already holding one can still be edited.

How to find out: the upgrade, when it stores names as tokens, writes one line to the application log,
"EntityAnalysisInlineScript.Code: n public properties in m inline scripts attached to a model have a name that is not a
token", and writes nothing when there are none. The line holds counts only, so open the scripts of the models flagged
Archive Key (Models, Inline Scripts) and look for a property whose name is not made of letters, digits and `_`. If there
is one, rename the property in the script, then run the Archive Keys reindex of Administration for the field so its
history is written under the new key. If no such line was logged, nothing changes.

### A request with an API Key reads the user's state

The state of the user of an API Key request, whether the user is blocked, the permissions of the user and the tenants
the user belongs to, is held in memory by each node and read from PostgreSQL once for a user and again when
`ApiKeyUserStateCacheSeconds` has passed, sixty seconds by default. A change to a user, a role, the permissions of a
role, a tenant, or a lockout or unlock, is announced to every node over the Resp connection and takes effect at once.
The value was five seconds and was the whole of the delay on a change before the announcement existed.

What to do: nothing, unless a change made directly in the database must take effect sooner, in which case lower the
value, or set it to 0 to read on every request. A request whose state cannot be read and is not held is refused with
401, and a token is checked against PostgreSQL on every request.
See [Authentication](../../Concepts/Authentication/index.md).

### A signed in user may invoke a model without an API key

In version 1 a user could invoke a model only if the user held an API key and the role of the user was allocated to the
model. In version 2 the API key is no longer a condition: a signed in user, by session cookie or bearer token, whose
role is allocated to the model may invoke it and send it to the inbound queue. Requests authenticated by API key behave
as before. A user who is deactivated or deleted is not admitted, nor is a user of a deactivated role who holds no API
key, and a role of one tenant gives no access to a model of another.

The permissions to recall are unchanged. The allocation of a role does not by itself let a user with no API key recall
the models of a running Model: the role needs Read Write Exhaustive (16) to recall an Exhaustive Adaptation, or Advanced
Analytics Recall (46) to recall an Advanced Analytics model. A user who holds an API key and whose role is allocated to
the Model recalls as before.

What to do: review the roles allocated to each model. Every active user of an allocated role can now invoke it, so
where a role was allocated to a model only so that one integration account in it could invoke, give that account a role
of its own and remove the allocation from the role that people sign in with.

### The permission of an API request is checked before its body is read

Every API endpoint that needs a permission refuses a user without it with 403 before the body is read or validated,
where a malformed body used to answer 400 first. A signed-in user who belongs to no tenant is refused 403 everywhere a
permission is needed. The version history endpoints and the analytics instance and model endpoints of Ask Jooby,
including the `/api/AdvancedAnalytics*` routes, are refused without the permission of the record they serve. The chart
endpoints need the permission of the data they draw, and the backtest chart is drawn on the server from a stored
backtest, so its request carries the backtest instance and no longer carries the figures. Every API answer carries
`Cache-Control: no-store` unless the endpoint sets its own.

What to do: nothing, unless a client relied on a 400 to a user without permission, or posted figures to the backtest
chart, in which case send the backtest instance identifier.

### Reading a record that does not exist answers 404

A GET of one record by its identifier, or by its guid, answers 404 when there is no such record, where it answered 200
with an empty body, or 204 for an Ask Jooby conversation, a preservation snapshot, a user preference and the case
journal layout. Lists are unchanged: an empty list is still 200.

What to do: nothing, unless a client treats an empty 200 or a 204 as "not found", in which case read 404 instead.

### The Ask Jooby defaults call OpenRouter and are tighter

A deployment that set none of these keeps the new value. The inference, embedding and reranker endpoints default to
`https://openrouter.ai/api/v1` (the reranker to `https://openrouter.ai/api/v1/rerank`) where they were
`https://inference.do-ai.run/v1`, so a key issued by the earlier provider is not accepted. The models are
`qwen/qwen3.8-27b` (`AskJoobyModel`, `AskJoobyValidationModel` and `AskJoobyAiAnalysisModel`), `baai/bge-m3`
(`AskJoobyEmbeddingModel`) and `qwen/qwen3-reranker-0.6b` (`AskJoobyRerankerModel`). The limits of a turn are lower: `AskJoobyMaxSpawnDepth` 4 (was 6),
`AskJoobyMaxSearchesPerTurn` 16 (was 64) and `AskJoobyMaxIterationsPerRequest` 40 (was 200).

What to do: where Ask Jooby is used, set `AskJoobyApiEndpoint`, `AskJoobyEmbeddingApiEndpoint`,
`AskJoobyRerankerApiEndpoint`, the models and `AskJoobyApiKey` explicitly to what the deployment uses, and raise the
limits where a turn needs them. See [Environment Variables](../../Concepts/EnvironmentVariables/index.md).

### Fewer failed sign-ins are allowed from one address

`LoginIpRateLimitAttempts`, the failed sign-ins allowed from one address within the window before that address is
refused, is 100 by default where it was 1000, and the attempt that reaches the limit is now refused. Successful sign-ins
are not counted.

What to do: nothing, unless many users sign in from behind one address, such as a proxy that does not forward the
client's address, in which case raise the value.
See [Environment Variables](../../Concepts/EnvironmentVariables/index.md).

### A summing TTL counter no longer takes a negative value

A refund or a reversal used to reduce a summing TTL counter, and the increment is now skipped when it would be negative
or not a finite number. What to do: where a refund must count, feed a separate counter with the absolute value of the
amount. See [TTL Counters](../../Configuration/Models/TTLCounters/index.md).

### Text over its limit only because of spaces is refused

The reason of a case analyst assessment and the owner, intended purpose and human oversight of a model governance record
are measured as sent and not after trimming, so text over its limit only on account of spaces at its ends answers 400. A
case whose workflow has no model, or a model with no tenant, now fails every case risk sweep, because the read is scoped
to the tenant. What to do: trim the text in the client, and give every case workflow a model that has a tenant.

### Case close refusals carry a message in the user's language

A case update that is refused on the closed status, the closed reason or the closed reason note now carries a message in
the language of the user, where it carried only its error code. The error codes are unchanged, so a client that matches
on the code needs no change. What to do: nothing, unless a client matches on the absence of a message.
See [Working, Closed, Diary and Suspend](../../Configuration/CaseManagement/WorkingClosedDiarySuspend/index.md).

### The graph is built one cycle later and retention is exact to the day

The graph build reads archive rows up to the previous cycle, so that a row that commits late is not skipped, and a row
appears in the graph one `WaitGraphBuild` interval later than before; a database that already skipped rows recovers them
by resetting `GraphBuildState`. The graph retention job now deletes every graph event older than `GraphRetentionDays`,
in chunks, including those in the default partition and those inside a monthly partition that is kept, where it used to
drop whole months only. Take a backup before the upgrade if events older than `GraphRetentionDays` matter.

### A graph picture too large to draw answers 400

`POST /api/Graph/Render` and `POST /api/Graph/Capture` answer 400 with the error code `RenderTooLarge` for a
neighbourhood that would draw more than 150 shapes, where they answered 500.

### Process starts and approved decisions

A process start that times out at the client keeps its unconfirmed row, which a retry adopts or a sweeper settles after
ten minutes, where it was abandoned and a retry started a second instance. A decision that is approved is claimed before
it is applied, so a request that is withdrawn while the apply runs waits and is refused with 409, and the case is not
closed after a withdrawal.

### The MessagePack client sends an explicit null as nil

In `WireSerialisationMode` MessagePack the single page application sends an explicit null in a number, boolean, date or
Guid member as nil, which the server refuses with 400, where it used to send the default value. Only a custom client
that sends such a null is affected.

### Older client builds are retired once, at the first build published after the upgrade

The server keeps the newest two client builds. Builds published by a release before the retention index existed are
found the first time a build is published after the upgrade (a key scan for their listings in the shared store, done
once and recorded by the field `LegacyScan` of the `ClientBuild:Index` hash) and retired like any other, so the first
build published after the upgrade removes every build older than the previous one.

Who is affected: a deployment that serves a tab from a build two or more releases old; that tab keeps what it loaded and
asks the network for anything else. What to do: nothing.

### A library process suspended by the guard is repaired at the next start

If a deployment guard version bump suspended a process Jube installed, the next start installs the library's document as
a new approved version and leaves the suspended version as history; a version suspended by a person is never replaced.

Who is affected: deployments whose library processes were suspended by the guard. What to do: nothing.

### The demonstration Reviewer has its own role

The demonstration user Reviewer is created in a role of its own, Process Reviewer, which holds the same permissions as
Administrator at the time, as Process Supervisor and Process Analyst do. A Reviewer that already exists is left as it
is.

Who is affected: deployments with the demonstration users. What to do: nothing; permissions granted to Administrator
later are not copied, so grant them to Process Reviewer if Reviewer needs them.

### Nothing demonstrational is added under a renamed example model

When a person has changed the demonstration model, even only renamed it, upgrades no longer create a Case Workflow or
statuses under it; on a fresh installation everything goes to the demonstration copy, and on
a [database in use](#what-the-upgrade-leaves-alone-on-a-database-in-use) no copy is made. A database that already
received them keeps them.

Who is affected: databases whose example model was renamed before the upgrade. What to do: nothing.

### The Cases list is new, and a filter's columns and order are used again

The list of the earlier Cases page showed one column for each column its filter stored, sorted by the order the filter
stored, and was capped at the first 100 cases. The list of version 2 always has its own columns, namely the selection
box, the risk, the case with its key and value, why it needs attention, the value, when it is due, the status with the
lock and, where permitted, the process, followed by Peek and Open. It adds a page of more cases by Load more, instead of
stopping at 100.

Case Workflow Filters and saved searches stored by version 1 keep their columns and their order, and nothing is
migrated. Where a filter stores columns they follow the list's own columns, in the order stored, with the names the
filter builder gives them. A stored case key, case key value, case number, status, lock or lock holder is not shown a
second time, because the list's own columns already show it. The filter's order applies as the Order control's As
filter, selected when the filter is chosen, with the case number breaking ties. A field a stored filter names that is no
longer offered, such as a payload field since removed, is skipped. The demonstration OpenCasesNotLockedByCreatedDate
filter carries columns and an order, so a fresh installation shows them.

Who is affected: every deployment with filters that store columns. What to do: nothing; open a filter in the Cases page
and, where a column is not wanted, remove it under Columns and order in the filter.

### Approvals of existing records

On a version 1 database that predates maker-checker, the migrations add the approval table and its permission rows, and
then:

* Stamp an approval for every existing live entity at its current version, so that current models keep running after the
  upgrade.
* Approve activation rules only where they had been approved by review (`ReviewStatusId` 4), the only state the engine
  ever activated, so a rule that was pending or rejected before the upgrade does not switch on at the first
  synchronisation.
* Drop the activation rule review status.

Without the back-fill, an upgrade would leave every model empty, because unapproved entities are not loaded.

Activation rules no longer have a review status. The review status column, its DTO and validation, its permission grant
and its page control are removed. Permission 41, formerly Allow Approved By Review, is kept as a row for referential
integrity and is excluded from the permission listing. The archive serialisation keeps the positions of the removed
fields unused, so existing archives still decode into the right fields.

### Arithmetic abstraction calculations

Calculations saved with an Add, Subtract, Divide or Multiply type are converted to the equivalent function by a database
migration. The two Abstraction Rules that were selected as Left and Right become tokens, and the result keeps the old
behaviour of storing zero for anything undefined:

| Old type | Becomes                                                                   |
|----------|---------------------------------------------------------------------------|
| Add      | `Matched = Abstraction.Left.Plus(Abstraction.Right).ZeroIfUndefined()`    |
| Subtract | `Matched = Abstraction.Left.Minus(Abstraction.Right).ZeroIfUndefined()`   |
| Divide   | `Matched = Abstraction.Left.RatioOf(Abstraction.Right).ZeroIfUndefined()` |
| Multiply | `Matched = Abstraction.Left.Times(Abstraction.Right).ZeroIfUndefined()`   |

A space in an Abstraction Rule name is written as an underscore in the token, as the engine has always done. The results
are the same as before, including a missing Abstraction Rule reading as zero.

A calculation whose Left or Right name cannot be written as a token (it is blank, or contains a character such as a
hyphen or a full stop) cannot be converted safely. The migration deactivates it rather than guess, and records what it
was as a comment in the function, so nothing is lost when the old columns are dropped:

```text
' Converted from Divide: Refunds-Sum / Total.Sales. Rewrite this as a function, then activate it.
```

A comment is not a valid function, so the calculation cannot be activated until the comment is replaced with a real
function, and a calculation that is not active is not compiled at model synchronisation. The calculations to rewrite are
found as follows:

```sql
select "Id", "Name", "FunctionScript"
from "EntityAnalysisModelAbstractionCalculation"
where "Active" = 0 and "FunctionScript" like '%Converted from %'
```

The same conversion is applied to the saved version history, so an earlier version of a converted calculation shows the
function that replaced it, or the comment. A name in a comment is cut to 100 characters and to a single line.

The migration then drops the three columns that held the old surface, `AbstractionCalculationTypeId`,
`EntityAnalysisModelAbstractionNameLeft` and `EntityAnalysisModelAbstractionNameRight`, from both the calculation and
the version tables. They are no longer read or written. The migration adds the columns back, empty, if it is reversed,
but it cannot restore what was in them, henceforth a database backup should be taken first.

### The demonstration dataset of Exhaustive Adaptation

The `UseMockDataExhaustive` Environment Variable is gone. A deployment that set it to True to obtain the demonstration
dataset now selects Demonstration dataset on each Exhaustive Adaptation. Existing Exhaustive Adaptations are migrated to
Archive, so until one selects Demonstration dataset it no longer trains on the demonstration rows.

### The documentation corpus of Ask Jooby

The corpus is loaded into `AskJoobyRagChunk` by a background task and not by a migration. The upgrade deletes every row
the table held, because the embedding column changes to half precision vectors of 1024 dimensions, so the first start
loads the whole corpus and Ask Jooby has no documentation to search until that has finished. After that each start
compares the corpus with the rows already there by hash, keeps unchanged rows and their embeddings, inserts what is new
and logically deletes what has gone. See [Operating the corpus](../../AskJooby/RagCorpus/Operating/index.md).

### Ask Jooby prompt errata

The instance-wide errata table is replaced by prompt additions. Any existing erratum is copied into the first tenant as
an addition with the description "Carried over from the instance wide errata".

### Where conversations started

Conversations that predate the record of what started them are marked on upgrade: those a case narrative points to as
case narrative, those a triage recommendation points to as case triage, those whose runs record a process instance as
process step, and the rest as started by a person.

## Routes that moved

The routes whose spelling version 1 shipped are served under that spelling, in particular the ten groups that carry
`ByCasesWorkflow...`: `CaseWorkflowAction`, `CaseWorkflowDisplay`, `CaseWorkflowFilter`, `CaseWorkflowForm`,
`CaseWorkflowMacro`, `CaseWorkflowPriority`, `CaseWorkflowStatus` (the `ActiveOnly` routes), `CaseWorkflowXPath`,
`EntityAnalysisModelRequestXPath` and `SessionCaseJournal`. Nothing needs changing in a client of those.

Some routes were renamed in version 2 for a reason of naming only. The version 1 spelling is still served beside the new
one, with the same behaviour and the same permissions, and is left out of the generated API description. A client keeps
working unchanged, and moving to the new spelling is optional:

| Version 1 (still served)                                                                                                                                                  | New spelling                                                                                      |
|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------|
| `GET /api/RedisCallCounter`, `RedisConnectionEvent`, `RedisConnectionMultiplexerMetric`, `RedisMetric`, `RedisSentinelEvent`, `RedisSentinelStatus`, `RedisSlowOperation` | the same names beginning `Resp`, for example `GET /api/RespMetric`                                |
| `/api/AdvancedAnalyticsInstance` and `/api/AdvancedAnalyticsModel`, every route beneath them                                                                              | `/api/AskJoobyAnalyticsInstance` and `/api/AskJoobyAnalyticsModel`                                |
| `GET /api/UserRegistry/ByEntityAnalysisModelGuid/{roleRegistryGuid}`                                                                                                      | `GET /api/UserRegistry/ByRoleRegistryGuid/{roleRegistryGuid}`                                     |
| `POST /api/GetByVisualisationRegistryDatasourceCommandExecutionQuery/{id}`, a JSON array of parameters in, the rows out                                                   | `POST /api/VisualisationRegistryDatasource/{id}/Card`, which takes an object and answers one card |

The following changed in a way that cannot be served under the previous shape, and a client that calls the version 1
route or shape receives the answer shown:

| Version 1                                                                                          | Version 2                                                                                                                                                                                                                                                                                                                                                                                                                       |
|----------------------------------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `POST /api/CaseFile/Upload` as a multipart form of `files`, `caseKey`, `caseKeyValue` and `caseId` | The same route takes one serialised body, in the wire format the application is configured for: `caseKey`, `caseKeyValue`, `caseId`, optionally `caseNoteId` or `caseResearchId`, `fileName`, `contentType` and `content` (base64 text in JSON, bytes in MessagePack). A multipart form is refused with 415. The file is capped at 25 MB and is scanned when [upload scanning](../../Concepts/UploadScanning/index.html) is on. |
| `POST /api/CaseFile/Remove`, with `id` in a form body                                              | `DELETE /api/CaseFile/{id}`. No application endpoint takes a scalar from a form, so the identifier is in the route; the old route answers 404 or 405. Removal on a case locked to another user now answers 409 `CaseLocked` unless the caller holds permission 18.                                                                                                                                                              |
| `POST /api/SanctionEntrySource/Import`, with `id` and `files` in a multipart form                  | `POST /api/SanctionEntrySource/{id}/Import`, with only `files` in the multipart form. A request with no identifier in the route is refused (404 or 405).                                                                                                                                                                                                                                                                        |
| `GET /api/Preservation/ExportPeek`, which answered the export as JSON                              | Removed with the stored peek it read, which the preservation redesign replaced; the route answers 404. `GET /api/Preservation/Summary` answers the counts per kind, and `POST /api/Preservation/ImportPreview` answers what importing a file would add, change and remove. Neither returns the content of the export.                                                                                                           |
| `POST /api/Preservation/Export`, which built and returned the encrypted package in the one request | Answers 404. Start an export with `POST /api/PreservationOperation` (kind 3, the password and the options), which answers 202 with the identity of a job; follow it with `GET /api/PreservationOperation/{guid}?waitSeconds=`, which names the package when the job has succeeded, then read the pieces from `GET /api/PreservationPackage/{guid}/Chunk/{sequence}` and join them in order. A package is held for 24 hours and belongs to the user who started the export. |

## Checking the upgrade

1. Start the application against a copy of the database first. The first start migrates it; the start-up log shows the
   warnings for former setting names and the notices for notifications, and nothing in it is an error.
2. Open the log line beginning `InfrastructureHealthMetricsPurgeStarter: retention in force` and confirm every period is
   the one you want before the first cycle runs.
3. Sign in as `Administrator`, open Administration, then Platform, then Security, then Users and issue a temporary
   password for a demonstration user, then sign in as that user.
4. Open a response elevation range that had a notifying rule and confirm the notification is the rule's; open one that
   was named in a notice and set it.
5. Where hooks name a credential, open one and confirm the name carries the tenant number, then make the hook fire from
   a case.
6. Call a route of the table above and a route of the ten groups with the API Key of a client, and confirm 200 and 404
   as stated.
