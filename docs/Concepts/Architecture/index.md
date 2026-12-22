---
layout: default
title: Architecture
nav_order: 1
parent: Concepts
---

# Architecture

Jube is open source transaction and event monitoring software. Jube is software for real-time data wrangling, artificial
intelligence, decision-making and case management.

Jube has wider utility; Abstraction values are returned in the real-time response payload, hence Jube can facilitate
data wrangling in a Function as a Service (FaaS) pattern. Response payload data is also stored in an addressable
fashion, to the effect of improving user experience for advanced analytical reporting, while also reducing database
resource \ compute cost.

Jube can be used in a variety of monitoring use cases, but is particularly suited for:

* Fraud or Abuse Detection and Prevention.
* IoT Service Efficiency Assurance.

Jube has only open source dependencies; It runs on commodity Linux Operating Systems and with Postgres databases. The
stateless nature of Jube allows for scaling to massive extremes.

## Software Architecture

Jube has a highly scalable architecture. Jube performs as much processing as possible in memory in predictably sized
thread capacity. Where database interactions are required, it is at a minimum against entities which are optimised to
return datasets quickly based on indexed key value pairs using a Resp instance, which is to say anything RESP wire
compatible in practice, with Redis being the server provided in the Docker Compose file and the only server that is
supported (see [Garnet](#garnet) for the server the platform is written towards as an ambition). Configuration and rule
compilation (this is .Net reflection) is done perpetually in background threads so that real-time request processing is
not interrupted with computationally expensive language interpretation. Archive storage of the response payload happens
asynchronously through message queues held in Resp, sometime after the response payload has been dispatched (and usually
in bulk). The Archive payload is comprehensive; When exploited via Postgres binary JSON functions and the functionality
inside Jube to promote keys, analytical reporting capability is enhanced to a great extent.

The software is written in C# and is presented as a single binary application, although it can be taken to be stateless
for the purposes of clustering. While a single binary, Environment Variables are used to enable or disable threads,
allocating threads based on desired architecture and work allocation.

Jube is intended to run on a commodity Linux open source infrastructure and has the following software dependencies:

* .Net 10 Runtime.
* Postgres database version 17. The Docker Compose file provides it by way of the pgvector image, the cluster image of
  `Jube.Cluster` builds Postgres 17, and the tests of the repository run against it. The application does not check the
  version of the server, and no other version is tested.
* A Resp server, RESP being the wire protocol made commonplace by Redis. The Docker Compose file provides Redis. Version
  6 or above is suggested (it probably works fine on earlier versions, as the commands used are basic), and RESP wire
  compatibility implies that it is possible to use KeyDB, DragonflyDB or any database compliant with the RESP wire
  protocol.

The migrations create the `vector` (pgvector) and `pg_trgm` extensions (`CREATE EXTENSION IF NOT EXISTS`), which Ask
Jooby and the log searches rely on, so the Postgres server must offer both, as the pgvector image of the Docker Compose
file does, and the credential that runs Migration must be allowed to create them.

Jube will of course run on Windows, or indeed any platform that is supported by the .Net runtime, however, alternative
platforms are not recommended for production use. Windows is not tested. Furthermore, Redis, the only supported cache
server, is not provided for Windows, so the cache is run on Linux, in a container or on another host. Unclear why
Windows would be a first choice, however.

## The parts of a deployment

A deployment is a small number of programs, of which only the first two and the cache are required to evaluate a
transaction.

| Part                                                 | What it does                                                                                                                  | Required |
|------------------------------------------------------|-------------------------------------------------------------------------------------------------------------------------------|----------|
| Jube instance                                        | The single application: web server and API, user interface, engine and background services, each switched on or off per node. | Yes      |
| Postgres                                             | The system of record: configuration, the archive of every transaction and its response, cases, audit and the network graph.   | Yes      |
| RESP cache (Redis)                                   | The state read and written while a transaction is evaluated: recent history by search key, counters and the like.             | Yes      |
| RabbitMQ                                             | An alternative way in and out: transactions on a queue, responses, activations and notifications published.                   | No       |
| R sandbox (`jube-r`)                                 | Runs R scripts for Ask Jooby and the analytical tools, isolated from the database, cache and application.                     | No       |
| Process engine (`fluxnova`)                          | Runs the business processes drawn as BPMN, described under [Processes](../../Configuration/Models/Processes/index.html).      | No       |
| Language model endpoint                              | The model Ask Jooby uses, an OpenAI compatible endpoint of your choosing, hosted or local.                                    | No       |
| Monitoring (`jube-monitoring`, `jube-otel-listener`) | Collects container, host and telemetry figures for the observability pages.                                                   | No       |

## The path of a transaction

A transaction arrives over HTTP, from the inbound queue of the database or from RabbitMQ, and is evaluated in memory
against the model it names, which the engine has compiled beforehand from configuration. The stages run in the order the
model page shows them: the fields are extracted from the request, IP intelligence, inline functions and scripts run,
gateway rules decide whether the model proceeds, sanctions, counters, graph recall and abstractions are read from the
cache and the database, calculations and trained models score, and the activation rules decide what the response says,
whether a case is raised and what is notified. The response is returned, and the archive, case creation and cache
updates are done by background queues so that they do not delay it.
See [Getting Transactions In](../Ingestion/index.html) and [Models](../../Configuration/Models/Models/index.html).

## Layers inside the application

A request from the user interface, the API, a process step or an Ask Jooby tool passes through the same layers: the
endpoint authenticates it and reads its body, the service checks the permission and the role security and validates, and
the data layer reads or writes through the tenant of the caller.
The [patterns](../../Developers/DesignPatterns/index.html) behind this are described separately.

## The edge

A deployment that is reachable over a network puts a load balancer or reverse proxy in front of Jube to offload TLS and
to share requests between instances. In a Jube Cluster that is HAProxy, whose intended place is the edge: see
the [deployment runbook](../../GettingStarted/DeployingWithJubeCluster/DeploymentRunbook/index.html#tls-offloading) for
what the shipped configuration does and does not do, the Postgres routing it also carries included.

## Message Queues

The work that follows a response is queued in Resp and not in the memory of the instance, so it survives an instance
that stops, and any instance serving the model may do it. There is one first in, first out (FIFO) list for each tenant,
model and message type, the tag queue being one for each tenant. The keys are described
in [Cache Schema](../Cache/CacheSchema/index.html#message-queues).

### Queue patterns

The queues are built from standard patterns:

* **Reliable FIFO queue.** A producer pushes to the tail of a list (`RPUSH`). A consumer moves messages one by one from
  the head to a processing list of its own (`LMOVE`), so that a message is at every moment in one list or the other.
  Nothing is popped and held only in memory.
* **Claim check.** The list holds message identifiers and each body is a string key of its own, written with the
  identifier in one transaction (`MULTI`, `SET`, `RPUSH`, `EXEC`). Identifiers are small and stay in memory, bodies can
  be held on disk.
* **Batching.** A consumer takes up to a batch of messages at once, reads their bodies in one `MGET` and settles the
  batch as a whole. A consumer does not wait for a batch to fill, and an idle consumer looks again every 100
  milliseconds.
* **Acknowledge (ack).** Once the work is done, the bodies and the processing list are deleted in one transaction.
* **Negative acknowledge (nack).** Where the work fails for a cause that can pass, the identifiers are moved back to the
  head of the queue in their original order, and the consumer waits before trying again. The wait doubles from one
  second to RespMessageQueueBackoffMaximumSeconds, for as long as it takes.
* **Orphan recovery.** Each instance renews a heartbeat key every 20 seconds, which expires after 60. Every 60 seconds
  each instance returns to the head of its queue any processing list whose owner has no heartbeat, so the batch of an
  instance that was killed is taken again within about two minutes. Recovery is suspended while the platform is held.
* **Dead letter and replay.** A message that can never succeed is written to a database table and acknowledged. An
  operator can put it back on its queue.

| Queue             | Message                                                                                          | Consuming threads on an instance   | Most taken at once       |
|-------------------|--------------------------------------------------------------------------------------------------|------------------------------------|--------------------------|
| Archive           | The transaction and its response, for Archive and ArchiveKey                                     | ArchiverPersistThreads (4)         | BulkCopyThreshold (1000) |
| Case              | A case to create or update, queued once the archive record is written                            | CaseCreationThreads (4)            | 1                        |
| Graph             | The archived transactions to add to the network graph, queued once the archive record is written | 1                                  | 1                        |
| AsyncInvoke       | A transaction sent to the asynchronous endpoint                                                  | ModelInvokeAsynchronousThreads (1) | 1                        |
| ActivationWatcher | An Activation Watcher entry                                                                      | 1                                  | 100                      |
| Tag               | A tag for an archived transaction                                                                | 1                                  | 100                      |
| Notification      | A notification to send                                                                           | 1                                  | 1                        |
| Webhook           | A webhook to call                                                                                | 1                                  | 1                        |
| Process           | A process start raised by an Activation Rule                                                     | 1                                  | 1                        |
| HoldLeg           | The outcome of a notification or webhook of a held or declined payment                           | 1                                  | 100                      |

Where `AMQP` is True, notifications, webhooks and process starts are published to RabbitMQ in place of these queues. The
consumers of those three RabbitMQ queues acknowledge on delivery, so the guarantees below do not extend to them.

### Order

Order is that of one list only: messages of one tenant, model and type are taken in the order they were queued. It is
not a promise that the work completes in that order, and nothing is ordered between lists.

* Several threads, and several instances, take from the same list at once, so a later batch can finish before an earlier
  one.
* A batch that is returned, by nack or by orphan recovery, goes back to the head, ahead of what is still waiting,
  although messages behind it may by then have been processed by another thread.
* A tag or HoldLeg message whose archive record does not yet exist is put back at the tail.
* A replayed dead letter joins the tail.

Work must therefore not rely on one message having been processed before another.

### Delivery and repeated effects

**Guarantee.** A queued message is delivered at least once. It can be processed twice where an instance stops after the
work and before the acknowledgement, where one message of a batch fails and the whole batch is returned, or where an
endpoint call times out although it arrived.

| Work                     | Effect of processing a message again                                                                                                                                                                                                      |
|--------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Archive                  | The record is not written twice: a transaction already in Archive is skipped. Its case and graph messages are queued again.                                                                                                               |
| Case                     | While the case it made is open or on the diary, that case is processed again and no second case is raised. If it has been closed since, another case is raised.                                                                           |
| Graph                    | The graph build for those transactions runs again.                                                                                                                                                                                        |
| Tag and HoldLeg          | None: tags are merged and an outcome already recorded is not added again.                                                                                                                                                                 |
| ActivationWatcher        | The entry can be recorded twice.                                                                                                                                                                                                          |
| Notification and webhook | It can be sent a second time. A webhook carries the same Idempotency-Key each time.                                                                                                                                                       |
| Process                  | The start can be sent a second time.                                                                                                                                                                                                      |
| AsyncInvoke              | The transaction is invoked again under the same identifier. The archive holds it once, but counters and activation effects can repeat. ActivationRuleIdempotency set to True stops a second TTL Counter increment, case and notification. |

The outcome of each notification and webhook of a held or declined payment is queued in turn and written to its archive
record once, waiting for that record and for the database where need be.

### Limits

A queue holds at most RespMessageQueueMaximumLength messages, and at that length the invocation that would add to it
fails. If Resp cannot be reached the invocation fails, and effects queued earlier in that invocation are still carried
out. A Resp crash or failover can lose the last second of writes. The identifier lists must fit in the memory of the
Resp server, at about 280 bytes a message, and the bodies need memory too, about 6 KB for a message of 3 KB, so the
memory of the server is sized for the whole of the longest outage the queues are to ride out
(see [Cache Schema](../Cache/CacheSchema/index.html#what-stays-in-memory)).

**Dead letters.** A message is set aside to the RespMessageQueueDeadLetter table, which operators read with database
access, only where it can never succeed. The reason is held in ReasonId:

| ReasonId | Reason                | When                                                                                                                                                                                                                                                      |
|----------|-----------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 1        | Integrity violation   | The database refuses the row under a key or integrity rule (Postgres 23502, 23503, 23505, 23514, 23P01).                                                                                                                                                  |
| 2        | Data rejected         | A value cannot be stored (Postgres 22001, 22003, 22007, 22008, 22021, 22P02, 22P05).                                                                                                                                                                      |
| 3        | Undeserialisable      | The message cannot be read.                                                                                                                                                                                                                               |
| 4        | Set aside by operator | An operator set it aside.                                                                                                                                                                                                                                 |
| 5        | Model removed         | An asynchronous invocation is for a model that has been deleted.                                                                                                                                                                                          |
| 6        | Archive row not found | A tag, or the outcome of a notification or webhook of a held or declined payment, has waited more than 24 hours for the archive record it belongs to while the archive queues of its tenant are empty. While those queues hold anything it keeps waiting. |
| 7        | Destination rejected  | The destination of a notification is invalid, or a webhook answered with a client error other than 408 or 429.                                                                                                                                            |
| 8        | Processing failed     | An asynchronous invocation failed with a general error before its transaction was archived. It is not retried.                                                                                                                                            |

Every other failure is retried. An archive batch that is refused for integrity or data is set aside as a whole, apart
from transactions already archived. Fields of a queued message are only ever added at the end of the type, never
renumbered or reused, as instances of two versions share a queue during an upgrade.

**Operator commands.** Jube.CLI moves messages between a queue and the dead letter table. Both commands read the
settings of the application from the environment, so run them with the environment of an application instance. `-cs`
replaces ConnectionString and `--resp` replaces RespConnectionString.

```
message-queue-replay --tenant <id> --model <guid> --queue <name> [--reason <name>] --from <utc> --to <utc>
message-queue-set-aside --tenant <id> --model <guid> --queue <name> --messages <number>
```

Queue names are Archive, Case, ActivationWatcher, Notification, Webhook, Process, Tag, AsyncInvoke, Graph and HoldLeg.
The Tag queue belongs to a tenant, so `--model` is left out for it. Reason names are IntegrityViolation, DataRejected,
Undeserialisable, SetAsideByOperator, ModelRemoved, ArchiveRowNotFound, DestinationRejected and ProcessingFailed, and
without `--reason` every reason is replayed. `--from` and `--to` bound the time the message was set aside.

Set aside takes messages from the head of the queue, which unblocks a list held by a message that keeps failing. A batch
an instance has in hand at that moment is not in the list, so it may be necessary to run the command again.

Replay puts each message back on its queue and marks its dead letter row with ReplayedDate, after which the row is not
replayed again and the retention purge removes it. The differences are:

- An archive transaction that is already archived, or that appears twice, is marked and not queued, so Archive never
  holds a transaction twice.
- An archive transaction set aside as Integrity violation or Data rejected may be there only because another transaction
  of its batch was refused, so each is written on its own, by the command itself, with its case. One the database still
  refuses returns to the dead letter table alone.
- A message that still cannot be read stays in the table.
- An asynchronous invocation for a deleted model stays in the table until the model is restored.
- A tag starts its 24 hour wait again.

A message whose cause has not been removed returns to the dead letter table.

**Watching.** The depth and activity of every queue are sampled each minute into RespMessageQueuePerformanceCounter, and
First Responder reports a queue that is deep, not draining, returning messages or dead lettering.

## During a Database Outage

With `RespHsetOffloadToPostgres` False, which is the default, a running instance goes on answering the invocation
endpoints under `/api/Invoke` while Postgres cannot be reached. Callers who authenticate by API Key are admitted from
the state of the user that each node holds in memory, announced to every node when it changes, and callers with a token
are refused. This is described
in [Authentication](../Authentication/index.html#invoke-endpoints-while-postgresql-is-unreachable).

* Models are those loaded before the outage; configuration changes are not picked up.
* The work that needs the database waits on its queue in Resp: the archive, tags, the outcomes of held payments, the
  Activation Watcher, process starts and, once their archive records exist, cases and graph building. It is retried
  until the database returns, and the queues grow for as long as it is away.
* Tags are accepted and applied after recovery.
* The queues, and the cache, must hold the whole outage: size the memory and disk of the Resp server for it (see
  the [deployment runbook](../../GettingStarted/DeployingWithJubeCluster/DeploymentRunbook/index.html#redis-and-sentinel)).

The following do not work until the database returns:

* Every API and page outside `/api/Invoke`, including sign in, and any request to `/api/Invoke` that carries a token and
  not an API Key.
* A call by an API Key whose user's state this node does not hold, which is a user not seen since the node started or
  since a change to that user was announced.
* `POST /api/Invoke/Queue/EntityAnalysisModel/{guid}`, which writes the request to the database.
* The first load of an Exhaustive instance that no active model holds.
* Starting or restarting an instance. Do not restart instances during an outage.

With `RespHsetOffloadToPostgres` True the cache payload and invoke idempotency records are themselves in Postgres, so
invocations fail while it is unavailable.

## Solution Layout

While presented as a single binary, the solution is separated into projects by responsibility, and it is helpful to
understand the principal ones as follows:

| Project          | Responsibility                                                                                                                                                              |
|------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Jube.App         | The host process, embedding the Kestrel HTTP web server, the API endpoints (in the Endpoints directory) and the user interface (in the Vue directory).                      |
| Jube.Service     | The service layer backing the API endpoints, where permissions are enforced.                                                                                                |
| Jube.Dto         | The data transfer objects exchanged with the API, which also carry the form layout metadata from which the forms of the user interface are drawn.                           |
| Jube.Validations | The validation applied to the data transfer objects in the server.                                                                                                          |
| Jube.Data        | Access to the Postgres database.                                                                                                                                            |
| Jube.Cache       | Access to the Resp cache.                                                                                                                                                   |
| Jube.Engine      | The background threads collectively referred to as the engine, being model synchronisation, real-time model invocation and the background services described further below. |
| Jube.Migrations  | The database Migrations.                                                                                                                                                    |

The user interface is a single page application written in Vue, which is compiled to static content served by the
Kestrel HTTP web server, and it is a fascia of the API endpoints, relying upon them for all data. There are no pages
rendered in the server.

## Migration

Jube handles its own database model installation and upgrade, a process known more commonly as Migration. When Jube
starts, and after establishing a connection to the Postgres database, a check is performed against a database table
called "VersionInfo" to establish what database changes need to be made to harmonise:

```sql
select *
from "VersionInfo"
```

The VersionInfo table has a row for each Migration that has been applied, comprising the Version (a number expressing
the date and time at which the Migration was written), the date and time at which it was applied and the name of the
Migration as a Description. An abbreviated example is as follows:

| Version        | AppliedOn           | Description                                         |
|----------------|---------------------|-----------------------------------------------------|
| 202209091323   | 2022-09-20 05:18:14 | AddExampleCaseVolumeEntryTableIndex                 |
| 20220426071427 | 2022-09-20 05:18:14 | AddEntityAnalysisModelAsynchronousQueueBalanceTable |
| 20220426071437 | 2022-09-20 05:18:14 | AddEntityAnalysisModelListValueTableIndex           |
| 20220429124900 | 2022-09-20 05:18:14 | AddActivationWatcherTableIndex                      |
| 20220429124901 | 2022-09-20 05:18:14 | AddArchiveKeyTableIndex                             |
| 20220429124902 | 2022-09-20 05:18:15 | AddArchiveTableIndex                                |

The list of required database changes, determined by cross-referencing the table VersionInfo with the available
Migrations compiled to the Jube instance, are subsequently executed in the specified order.

When the Migrations have run, Jube analyses every table that has never been analysed, using the same credential, so that
the query planner knows the size of the small tables that Migration has just created and filled. Postgres only analyses
a table automatically after fifty rows have changed, so without this a table of a few rows, such as the case workflows,
is planned as though it were large, and a dashboard query joining it to a large table can take a minute instead of
milliseconds. A failure to analyse is logged as a warning and never stops Jube starting.

Migration requires the following DDL permissions:

* CREATE TABLE.
* CREATE INDEX.
* INSERT.

DDL permissions cannot always be assured in production configurations, especially as the implementation becomes more
distributed. For this reason the Migration will use the connection string in the MigrationConnectionString Environment
Variable where it is provided, allowing the elevated permissions to be kept apart from the ConnectionString used
otherwise, which it falls back to (with a warning being logged) in its absence.

Migration can be overridden by Environment Variable:

```text
EnableMigration=False
```

The default EnableMigration is set to True, and is taken to be the case throughout this documentation.

In the event Migration is disabled,
the [Fluent Migrator Command Line Runner](https://fluentmigrator.github.io/articles/runners/runner-console.html) will
need to be executed separately, targeting the Jube.Migrations.dll binary for Postgres 11.0.

Most migrations only add structure, but some tighten integrity by adding unique indexes, and those repair existing data
first so that the index can be created:

* Names that must be unique among live (not soft deleted) rows, compared case insensitively, are enforced by the
  database: a User name across the whole instance, a Case Workflow name within its Model, a Case Workflow Action,
  Display or Filter name within its Case Workflow, a Visualisation Registry name within its tenant and a Visualisation
  Datasource or Parameter name within its Visualisation Registry. A row that duplicates an earlier one is renamed by
  appending ` [dup Id]` (the Id of the row), so nothing is deleted and the row can be found and corrected afterwards.
* A Role can be granted to an entity only once. On the twelve Role Allocation tables (Case Workflow, Status, XPath,
  Action, Display, Filter, Form and Macro, Visualisation Registry, Datasource and Parameter, and Entity Analysis Model)
  a repeated live grant is soft deleted, keeping the earliest, with `DeletedUser` set to `Migration`. Granting the same
  Role to the same entity again returns the grant that exists.
* `UserRegistry` gains a nullable `TokensValidFrom` column, used for session revocation (see Authentication Concepts).

Where the data of an existing instance matters, it is advised to run the migration against a copy first and look at the
rows renamed with ` [dup ` in the name, since the migration takes the place of a person deciding which duplicate to
keep.

Migrations do not exist as a concept for Resp in the same manner, as this is a schemaless Key \ Value Pair in memory
database where Keys are upserted (inserted or updated on existence). Henceforth, Resp does not have a schema, although
values do have a very specific structure native to Jube, as described
in [Cache Schema](../Cache/CacheSchema/index.html). Where a prefix has been renamed between releases, the keys are
carried across by a Migration in the same list as those for the database, hence no separate step is required.

## Embedded Kestrel HTTP Web Server

The Jube instance exposes an embedded web server by the name Kestrel. As long as the application started without error,
itself a simple matter of ensuring the .Net runtime and Postgres database connection, then HTTP requests can be made.

All HTTP requests will be targeted at the Kestrel webserver, and include:

* Static content, being the compiled user interface (its HTML shell, javascript, styles, fonts and images), which is not
  subject to authentication. The user interface is entirely dependent on the API endpoints, and presents nothing of
  substance until the user has authenticated.
* The API endpoints (Minimal API, backed by the service layer) which are subject to authentication, except for the login
  and logout endpoints and the readiness probe. The invocation endpoints are intended for integration and also require
  authentication (a JWT or an API Key). The API is a variety of endpoints that are parametrized as JSON post bodies, and
  less frequently querystring values. The API is documented via Swagger
  at [http://localhost:5001/swagger](http://localhost:5001/swagger), once the Jube instance is running and responding to
  HTTP requests, and subject to authentication. It follows that any interaction that can be achieved in the user
  interface, can also be achieved via API directly, subject to authentication.

Authentication relies on a standard implementation of JSON web tokens sent in the HTTP header called Authorization (as a
Bearer token), or an http cookie called authentication-jwt, one of which must always be present except for
unauthenticated resources (an API Key in the X-API-KEY header is the alternative for integration).

The JSON web token is signed (HMAC-SHA256), not encrypted, using Environment Variables:

```text
JWTValidAudience=http://localhost:5001
JWTValidIssuer=http://localhost:5001
JWTKey=<a long random value, at least 32 characters>
```

| Value            | Description                                                                                                                                                |
|------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------|
| JWTValidAudience | The server domain that is allowed the token.                                                                                                               |
| JWTValidIssuer   | The server domain that issued the token.                                                                                                                   |
| JWTKey           | The signing key for the token. It has no default and is not generated: it must be supplied as an Environment Variable, and Jube will not start without it. |

Notwithstanding a stateless architecture, the token contains a single claim type of Name
(http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name), which will contain only the username (e.g. Administrator).

## Custom HTTP Response Headers

Arbitrary HTTP response headers can be injected into every response by inserting rows directly into the
`HttpResponseHeader` table (Header, Value columns). There is no page in the user interface for this, as rows are read
once into an in-memory dictionary at startup and applied to every response by middleware, so a change to the table
requires a restart of the instance to take effect.

A baseline set, being `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`, `Cross-Origin-Resource-Policy` and a
`Content-Security-Policy`, is supplied by a FluentMigrator migration
(`Jube.Migrations.Branches.PenTestGbkRemediation.SeedDefaultHttpResponseHeaders`), with `Cross-Origin-Opener-Policy` and
`Cross-Origin-Embedder-Policy` added by a later one, so a fresh instance already carries them without any intervention.
`X-Content-Type-Options: nosniff` is set unconditionally by `RequestHardeningMiddleware` and `Strict-Transport-Security`
by `UseHsts()`/`AddHsts()` (365 days, `IncludeSubDomains`), hence neither needs a row in this table.

The `Content-Security-Policy` of a new installation is as follows. Script and style are allowed from the origin only,
with no inline script, no inline style and no `'unsafe-eval'`:

```text
default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data: blob:; connect-src 'self'; worker-src 'self' blob:; child-src blob:; font-src 'self' data:; frame-ancestors 'none'; base-uri 'self'; form-action 'self'
```

The client shell, `index.html`, carries no inline script: the one small script that reloads the page once when the
application bundle fails to load is the file `/boot-retry.js`. Nothing in the client evaluates a string as code. The
query builder of the rule editors and filter builders is given its five templates (`group`, `rule`, `filterSelect`,
`operatorSelect` and `ruleValueSelect`) as precompiled functions from `src/ruleBuilder/queryBuilderTemplates.ts`, and
the vendored jQuery QueryBuilder bundle ships without the doT template compiler, which compiled templates with
`new Function` and looked up the global object with `eval`. The Ask Jooby chat sets every option of the deep-chat
element as a property, never as one of the attributes deep-chat would compile into a function. A unit test fails on any
`eval`, `new Function` or string timer in the source or in a script served from `public`, and on any such deep-chat
attribute; a test of the parity of the templates with the stock doT output keeps the rendered markup identical; and the
Playwright stack fails any page that raises a `securitypolicyviolation`, with a walk of the rule builder, the filter
builders, Ask Jooby, the activation map, the process editor and a code editor under the policy.

Style follows the same rule. The shell carries no `<style>` element: the loading status is styled by the stylesheet
`src/assets/boot.css`. No template carries a `style` attribute; the menus and popovers anchored to their buttons with
CSS anchor positioning name their anchors with classes, and every computed style is a Vue `:style` binding, which the
browser applies through the CSS object model that the policy does not govern. Styles built at run time are constructed
stylesheets adopted by the document, never `<style>` elements: the chart palette of the datasource cards, the theme of
every CodeMirror editor (a build plugin, `vite.config.styleMod.ts`, makes CodeMirror's `style-mod` adopt its sheet into
the document as it already does into a shadow root, and fails the build if `style-mod` changes), and the look of the
template preview, which is drawn in a frame sandboxed with `allow-same-origin` and without `allow-scripts`, so the host
can adopt its stylesheet into the frame while nothing in the frame can run. The charts drawn by the server for the
client are rendered in the external style mode of `Jube.Charting`, which carries classes and no `<style>` element, takes
its rules from `/css/jube-charting.css`, and moves any custom series colour into a `data-custom-properties` attribute
that the chart component applies through the CSS object model once each declaration is confirmed to set a custom
property to a hex colour. A browser applies a policy even while parsing markup that is never shown, so a chart that
carried a `<style>` element would raise a violation before it was drawn; the inline style mode is kept for charts shown
as images, such as those in Ask Jooby answers, where the policy of the page does not reach. The markdown tables of Ask
Jooby answers align their cells with classes in place of the style attributes the chat library would write. A unit test
fails on any static style attribute in a template or the shell, on any source that creates a `<style>` element, writes a
style attribute or builds markup carrying either, and on a `style-mod` that no longer matches the build plugin.

No script the client loads names another origin, and the bundle carries no script tag that would: deep-chat's notice
that its Azure speech module needs Microsoft's speech SDK from `aka.ms` is cut from the bundle by a build plugin,
`vite.config.deepChat.ts`, which fails the build if that notice changes or if any chunk of the bundle carries a script
tag with an address on another origin.

The client shell is served only for the routes of the client. The build writes `client-routes.json` into `wwwroot` from
`src/router/clientRoutes.json`, which a unit test generates from the Vue router itself and fails on when the two differ,
so the list cannot drift from the router. A GET or HEAD for an address with no file extension and no `api` segment is
answered with the shell when it matches one of those routes, each literal segment compared without regard to case and
each parameter taking exactly one segment that satisfies its pattern (`/cases/42` does, `/cases/x` does not), and 404
with no body otherwise. A link to an address the client does not know is therefore a plain 404 from the server and not
the client's own not found page.

Nothing in the application changes the policy, so a different one is applied by updating the row, as below, and the user
interface should then be exercised under it before it is relied upon.

Anything beyond the baseline, such as a stricter `Content-Security-Policy` or a header specific to one deployment, is a
matter of updating or inserting a row, for example:

```sql
INSERT INTO public."HttpResponseHeader" ("Header", "Value")
VALUES ('Content-Security-Policy',
        'default-src ''self''; script-src ''self''; style-src ''self''; img-src ''self'' data:');
```

## Containerisation

To the extent that it is thought by the technical end user that Containerisation differs from lightweight Linux Virtual
Machines, it is fully supported.

Environment Variables required by a Jube instance are passed as an operating system Environment Variable (the default
way to pass invocation values to a container image).

The Docker Compose file in the root of the repository provides a complete arrangement, comprising the Postgres database
(postgres), the Resp cache (resp, being Redis) and the Jube instance (jube), alongside supporting services for
monitoring (jube-monitoring), the execution of R scripts (jube-r), the receipt of OpenTelemetry (jube-otel-listener) and
the Fluxnova process engine behind [Processes](../../Configuration/Models/Processes/index.html) (fluxnova). The
behaviour of a Jube instance under an orchestrator is described in [Orchestration](../Orchestration/index.html).

## Cache

Resp is the cache in the Jube software architecture and assures consistent and real-time responses. Ensure the
RespConnectionString environment variable string (the host name or IP of the remote Resp server or cluster, being
localhost by default and resp in the Docker Compose file) as follows:

```text
RespConnectionString=?
```

Cache has extreme performance demands and should be entirely uncontested when real-time tolerances are demanded.
Furthermore, cache should be forced almost entirely into memory, which in the case of Redis is the only option anyway.
Ensuring that cache has an uncontested in-memory habitat is not all that achievable without offloading these entities to
a separately sized and memory optimal process and server (this is complicated by Redis being a single thread, so the
cache server is given its own host or container, sized for memory).

Given Resp being used as a cache the installation by its nature will be entirely in memory and writing to disk, which is
asynchronous in the form of an Append Only File (AOF), exists for recovery only. In memory databases need meticulous
capacity planning and monitoring, so not to allow for a situation where memory runs out and keys are evicted (a
disastrous situation for Cache integrity). Key eviction is so problematic that Redis is run with
`maxmemory-policy noeviction`, so that at the limit a write is refused instead of a key being evicted.

### Garnet

The platform is written to the RESP protocol and not to one product, and Redis is the only supported server. Garnet is
an ambition: its tiered storage (`--storage-tier`) would let the string values, which are the cached payloads, the
invoke idempotency records and the bodies of queued messages, spill to disk, so that the memory of the server would not
have to be sized for the whole of the longest outage. It is not supported today. The store log of Garnet does not return
disk space reliably, and Redis is therefore sized for memory instead
(see [Cache Schema](../Cache/CacheSchema/index.html#what-stays-in-memory)). The measurements of the study are
on [Benchmarks](../../Developers/Benchmarks/index.html#garnet-tiered-storage-a-study-of-an-unsupported-option).

## Load Balancing

A Jube instance is designed in an entirely stateless manner such to sit behind a standard HTTP load balancer. In HTTP
load balancing, requests to the load balancer are sent to different backend servers in rotation, allowing for horizontal
scalability. There is no session state within the Jube instance for any HTTP interaction, hence server affinity is not
required (state is offloaded to the Postgres databases where required).

There is no specific configuration required of a Jube instance to achieve load balancing, with the configuration being
offloaded to the load balancer itself.

A Jube instance exposes a self-hosted and embedded HTTP web server called Kestrel which supports SSL \ HTTPS schemes,
however by default the certificate is self-signed and intended to secure internal transport only. In the event a Jube
instance is made available over a public or corporate network, it is advisable to implement a reverse proxy or load
balancer for the purposes of offloading the SSL \ HTTPS schemes, even if there exists only a single backend server.
While the Kestrel embedded HTTP web server can support SSL with own certificates, it is not commonly used to support own
SSL \ HTTP schemes in production use.

## RabbitMQ Load Balanced Distributed Installation with Cache Offload

In addition to HTTP interfaces to a Jube instance, RabbitMQ (supporting AMQP protocols) can be used for model
invocation. The purpose of the RabbitMQ is to provide the following additional capabilities:

* The response payload available otherwise by HTTP response is emitted on an exchange called 'jubeOutbound' that can be
  subscribed to by consumers as required. This may take place even if model invocation has taken place via HTTP.
* The request payload otherwise sent by HTTP request can be placed into a queue called 'jubeInbound' along with certain
  routing headers that would otherwise be in the HTTP URL stub.
* Activation Rule matches are sent to an exchange called 'jubeActivations' for consumption by the Watcher in the user
  interface, but can be otherwise subscribed to by consumers as required (noting this data is largely a reduced version
  of what is available in jubeOutbound exchange). If RabbitMQ is not enabled, the same effect is achieved for supporting
  Watcher functionality by relaying through the Publish \ Subscribe functionality of the cache or polling the
  ActivationWatcher table in the database.
* Notifications dispatched as a consequence of an Activation Rule match can be placed to a queue called
  "jubeNotifications". If RabbitMQ is not enabled, the same effect is achieved for Activation Rule Match Notifications
  by the Notification message queue held in Resp (notifications sent via the case management system are sent directly).

To enable RabbitMQ, the following Environment Variable needs to be updated:

```text
AMQP=True
AMQPUri=amqps://hostname:secret@cow.moo.cloudamqp.com/hostname
```

| Value   | Description                                                                                                                          |
|---------|--------------------------------------------------------------------------------------------------------------------------------------|
| AMQP    | True or False to signify that connections should be established via the AMQPUri connection string to the RabbitMQ server or cluster. |
| AMQPUri | The connection string to the RabbitMQ server.                                                                                        |

## HTTPS Highly Available Load Balanced Distributed

Jube is a single process, but given the stateless nature it can be clustered and arranged in a highly available manner.
Given the comprehensive nature of the Jube instance, it is foreseeable that certain services, which would be background
threads consuming resources, may not be used despite being instantiated by the default Environment Variable
configuration (although they will be wait sleeping if not in use, so the effect is minimal).

Jube instances can be arranged in a highly available fashion as backend servers to a load balancer, yet also with
services allocated to individual servers. In such an arrangement, clients and integrating systems make HTTPS requests to
a load balancer, which offloads SSL and sends the requests in rotation to two or more Jube instances provisioned for the
Invocation API and Engine, and separately to two or more Jube instances provisioned for the user interface and its API
functions. Further Jube instances, receiving no requests from the load balancer save for the Ready Endpoint, are each
provisioned for a single background purpose, being Exhaustive training, Reprocessing and the remaining low footprint
threads. Every instance connects to the same Postgres database and the same Resp cache, and, where enabled, to the same
RabbitMQ server.

{% comment %}DIAGRAM id=concepts-architecture-highly-available-distributed
conveys=one binary provisioned by Environment Variable into differing roles behind a load balancer, all sharing the same
database and cache
description=Top: a box "Clients and integrating systems" with an arrow labelled "HTTPS" down to a box "Load balancer
(SSL offload)". From the load balancer two groups of arrows labelled "HTTP, in rotation": the first to a group of two
identical boxes "Jube instance: Invocation API and Engine"; the second to a group of two identical boxes "Jube instance:
User Interface static content and CRUD type API". To the right, not connected to the load balancer, a column of three
single boxes: "Jube instance: Exhaustive training (EnableExhaustiveTraining)", "Jube instance: Reprocessing
(EnableReprocessing)", "Jube instance: other low footprint threads (Sanction, Cases Automation, Search Key Cache, TTL
Counter, Notification, Cache Prune)". Bottom row of three shared stores: "Postgres database", "Resp cache (Redis)",
"RabbitMQ (optional, AMQP=True)". Every Jube instance box has an arrow down to Postgres and to Resp; the Invocation
instances and the low footprint instance have dashed arrows to RabbitMQ, labelled with the queue jubeInbound inbound and
the exchanges jubeOutbound, jubeActivations and queue jubeNotifications outbound. A dashed arrow labelled "GET
/api/ready" from the load balancer to each instance it balances.{% endcomment %}

The above arrangement would be overly distributed for most use cases, but serves to explain the concepts.

The instances are provisioned for their purpose using Environment Variables. In the above arrangement there is
provisioning for the following:

* Invocation API and Engine.
* Other CRUD type API functions for the User Interface.
* Other low footprint threads.
* Exhaustive training.
* Reprocessing.
* User Interface HTML, js and Static Content.

Although presented in more detail in subsequent sections of this documentation the real-time model data is processed via
either an HTTP endpoint or an AMQP queue called jubeInbound.

The invocation HTTP API endpoints are intended for integration and, in the manner of every other API endpoint, require
authentication by a JSON Web Token or, as is encouraged for integration, an API Key. The invocation HTTP API endpoints
are available by default, hence an Environment Variable change is not required. Invocation over HTTP can be switched off
for an instance altogether, in which case the invocation endpoints return the Not Found HTTP Status, by updating an
Environment Variable as:

```text
EnablePublicInvokeController=False
```

Model processing relies on a complex set of background threads collectively referred to as the engine.

While the embedded Kestrel HTTP web service is responsible for processing requests, it is transposed to the engine.

AMQP meanwhile is handled directly via the engine.

Generally speaking, all but the most rudimentary user interface serving requires the engine to be enabled in the
Environment Variable. The engine is enabled by default but can be disabled by Environment Variable:

```text
EnableEngine=False
```

Several threads are instantiated by the engine as default, but can be disabled from their default via Environment
Variables:

```text
EnableSanction=False
EnableReprocessing=False
ReprocessingThreads=1
EnableExhaustiveTraining=False
EnableCasesAutomation=False
EnableSearchKeyCache=False
EnableTtlCounter=False
EnableNotification=False
```

| Value                    | Description                                                                                                                                                                                                                                                                                                   |
|--------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| EnableSanction           | Responsible for loading and serving sanctions check requests on the instance (in both model processing and direct request via HTTP).                                                                                                                                                                          |
| EnableReprocessing       | Responsible for reprocessing data from the archive through the models in a similar manner as real-time. Useful when new model configuration has been put in place and data needs to be modified. It is extremely intensive. Has provision for concurrency between instances and multiple ReprocessingThreads. |
| ReprocessingThreads      | The number of threads allocated to reprocessing.                                                                                                                                                                                                                                                              |
| EnableExhaustiveTraining | Responsible for training anomaly detection and neural network models. A computationally expensive process and care should be taken to isolate from real-time processes for risk of degradation of real-time model invocation response time.                                                                   |
| EnableCasesAutomation    | Responsible for case scheduling, specifically the reopening and closing of cases on lapse of expiry date. This routine has poor concurrency and it is suggested that there be only a single instance at this time.                                                                                            |
| EnableSearchKeyCache     | Responsible for the background processing of Abstraction Rules designated as being cached (this is aggregations having been precomputed rather than being online in the real-time model invocation). There may only be a single instance as there is no concurrency available.                                |
| EnableTtlCounter         | Responsible for the background maintenance of TTLCounters. There may only be a single instance.                                                                                                                                                                                                               |
| EnableNotification       | Responsible for the background dispatch of Notifications, either by connecting to RabbitMQ or consuming the Notification message queue held in Resp.                                                                                                                                                          |
| CachePruneServer         | Responsible for the deletion of data from the Payload and PayloadLatest structures of the cache. True by default.                                                                                                                                                                                             |
| WaitCachePrune           | The time in milliseconds between the cache being pruned for expired payload and latest entries, being 10000 by default.                                                                                                                                                                                       |

The engine has many further background services, each enabled or disabled in the same manner, and the complete list is
maintained in [Environment Variables](../EnvironmentVariables/index.html).

Such is the reliance of Jube upon the Kestrel HTTP web server, there is no means to disable it, henceforth, and subject
to authentication in many cases, the User Interface HTML, js and Static Content and other CRUD type API functions will
always be available.

## Database and Cache High Availability Considerations

A Jube instance is stateless however the platform application itself would be stateful given a dependence on the
database and cache.

High availability of neither the Postgres database nor the Resp cache is within the scope of this documentation, as the
manner in which high availability is achieved is standard and generic.

It is suggested that storage be offloaded to highly durable external storage in the case of archive and highly
performant local storage in the case of Cache. WAL should be written to separate high performance disks and asynchronous
write usage maximised. In the context of resilient failover with disks offloaded, the failure of the Postgres instance
is quite implausible, and the implementation can be scaled up, rather than out, which is both easier and cheaper.
