---
layout: default
title: Platform Hold
nav_order: 10
parent: Administration
grand_parent: Configuration
---

# Platform Hold

The platform hold is a single switch that stops the transaction flow and every looping background task, so that the
Postgres database or the RESP cache can be moved to a new server underneath a running platform without losing a
transaction. A landlord holds the platform, waits until every node reports that it is quiet, moves the store, gives the
running nodes the new connection string, and releases. What was waiting carries on. Only the real time response is lost,
for the transactions that arrive during the hold.

It is deliberately small. There is one switch, with a reason and some tracking of who changed it and what each node is
doing, and nothing else: no banner, no scopes and no separate switches for transactions and for jobs.

The Platform hold page and the [Environment Settings](../EnvironmentSettings/index.html) page are in the Platform hub of
Administration and are available to the landlord only.

## What the hold does

While the platform is held:

| What                  | What happens                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                 |
|-----------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Transactions          | A transaction that has not yet been admitted waits at a gate before it is claimed for idempotency, whether it arrived by HTTP, from the inbound queue, from AMQP or from reprocessing. The caller of an HTTP request waits. When the model has implicit asynchronous responses switched on, the caller gets the usual stand-in response after the model's timeout, and the transaction completes after the release. A transaction already admitted runs to completion. A caller that sends the same request again gets one processing, as always, because the idempotency claim is only made after the gate.                                                                                                 |
| Reprocessing requests | A request for a reprocessing run made while the platform is held is accepted and waits, and a run in progress parks between records. See [Reprocessing Instance](../../Reprocessing/ReprocessingInstances/index.html).                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       |
| Background tasks      | Every looping task parks at its next natural pause point: the timed background jobs, the archiver, case creation, tagging, the queue relays, model synchronisation, the process engine services, the sweepers and caches, the heartbeat loops and the training workers. A task finishes the statement it is in and then waits. Model synchronisation parks at the very top of its loop, before it opens a connection. A synchronisation pass already begun runs on to the point where it publishes, and the node is not quiet until it has.                                                                                                                                                                  |
| Message broker        | All four RabbitMQ consumers (notifications, webhooks, processes and the inbound queue) cancel their consumer when the hold lands and consume again when it is released. Messages stay in the broker and nothing is acknowledged or dropped by the hold. A node that starts while the platform is held does not consume at all until the release. A message that had already been delivered to a node when the hold landed waits at the gate. The notifications, webhooks and processes consumers acknowledge on delivery, so those few messages live only in memory until the release. The inbound queue consumer acknowledges manually, so its messages are delivered again by the broker if the node dies. |
| Pages and the API     | Every call to `/api/` outside the open set below is answered with HTTP 503, the header `X-Platform-Hold: true`, `Retry-After`, `Cache-Control: no-store` and a body of `{"code":"PlatformHold","message":"..."}`. The single page application recognises this response, and sends a landlord to the Platform hold page and anyone else to the maintenance page. The two live event streams end at their next heartbeat, and the browser then meets the same response on its next call.                                                                                                                                                                                                                       |
| Monitoring            | `Jube.Monitoring` reads the hold at the top of every sampling interval and skips the whole interval while the platform is held.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                              |

## What stays open

| What                      | Why                                                                                                                                                                                                                                                                                                                                                                                         |
|---------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `/api/Ready`              | The health endpoint that Helm, the container health checks and HAProxy call. It touches no store and stays healthy, so a held node is never taken out of rotation.                                                                                                                                                                                                                          |
| Sign-in and sign-out      | `/api/Authentication`, `/api/Session`, `/api/AntiforgeryToken`, `/api/Me`, and the descriptions the application needs to start (`/api/WireSchema`, `/api/FormModel` and `/api/GridModel`). Everyone can sign in, because the hold cannot tell a landlord from anyone else before they have signed in. A landlord lands on the Platform hold page and everyone else on the maintenance page. |
| The hold and the settings | `/api/PlatformHold` and `/api/EnvironmentSetting` pass the hold, authenticate as usual, and refuse anyone who is not the landlord themselves.                                                                                                                                                                                                                                               |
| The shell                 | The single page application, its files and the service worker are served as usual. A held platform is recognised inside the application, never by a server redirect.                                                                                                                                                                                                                        |
| `/api/Invoke`             | It does not answer 503. It parks, as described above.                                                                                                                                                                                                                                                                                                                                       |

Sign-in is the one path that still writes to Postgres while the platform is held: a row for each attempt in the sign-in
audit and the counter of failed passwords. That is kept on purpose, because a record of a sign-in is a security record.
A sign-in made after the database has been copied is therefore recorded in the old database only, and in the audit log
file of the node. Quiesced does not wait for sign-ins.

## The pages

### Platform hold

The page shows whether the platform is running or held, who last changed the switch, when, and the reason. To hold, give
the reason (required, at most 500 characters) and choose Hold the platform. To release, choose Release the hold. The
reason is kept when the hold is released, so the page shows the reason for the latest hold. A change carries the version
of the switch as it was read, so if another landlord changed it first, the page says so and shows the latest state
instead of saving over it. Every hold and release is kept in an append-only history, with the user, the time and the
reason.

The Nodes table lists every node that has reported, refreshed every few seconds:

| Column                 | Meaning                                                                                                                                                                               |
|------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Instance               | The host name of the node.                                                                                                                                                            |
| State                  | Live, Stopped or Not responding. A stopped node, or one that is not responding, is not counted. See below.                                                                            |
| Reported               | When the node last wrote its report. A node writes when its report changes and otherwise every 30 seconds, as a heartbeat, so a running node never shows a time much older than that. |
| Held                   | Whether the node has applied the hold.                                                                                                                                                |
| Quiesced               | Whether the node is safe to migrate underneath.                                                                                                                                       |
| Transactions in flight | Transactions admitted past the gate and still being processed.                                                                                                                        |
| Job runs in flight     | Runs of background jobs that are under way and not parked.                                                                                                                            |
| Requests in flight     | Interactive requests being served by the node.                                                                                                                                        |

A node is quiesced when it is held and all three counts are zero. When every live node is quiesced, the page says that
every live node is quiesced and that it is safe to migrate. Until then it says how many live nodes are quiesced of the
live nodes. Wait for that message before moving a store. The requests that count towards quiesced are those to the pages
and calls that are turned away during a hold. The health probe, this page's own refresh and the other calls that stay
open during a hold (listed above), and the downloading of the pages and their files, are not counted, so the message
does not flicker because of them.

The nodes shown are those that have written a row. A row is never removed, so a node that has stopped stays in the list,
and the page does not count it:

| State          | Meaning                                                                                                                                                  | Counted |
|----------------|----------------------------------------------------------------------------------------------------------------------------------------------------------|---------|
| Live           | The node reported within the last 2 minutes and has not been stopped.                                                                                    | Yes     |
| Stopped        | The node was stopped in an orderly way and marked its own row as stopped on the way out, even when it was held. It clears the mark when it starts again. | No      |
| Not responding | The node did not stop in an orderly way and has not reported for more than 2 minutes, so it is taken to have crashed.                                    | No      |

The two minutes are the ones the model synchronisation page allows a node before it shows it as unavailable, and they
are the same fixed value in the code. A running node refreshes its row every 30 seconds, so it is never taken for a
crashed one. Stopped and not responding nodes are still listed, with their state, so you can see why they are not
counted, and the page says how many are not counted. If no node is live, the page does not say that it is safe. A node
that crashed and is started again is live as soon as it reports.

How soon a hold takes effect is the interval at which every node reads the switch, `PlatformHoldPollMilliseconds`, 2
seconds by default, plus the time the node takes to reach its pause points. A node that cannot read the switch keeps the
state it last knew.

### Maintenance

Anyone who is not the landlord, and any call turned away with the hold response, is taken to the Maintenance page. It
says that the platform is in a hold state for maintenance, offers sign out, and asks the platform every few seconds
whether the hold has been released. When it has, it returns the user to the page they were on, or to the start when
there was none. The question goes to `/api/PlatformHold/Status`, which anyone can ask and which is answered from the
memory of the node without touching a store. It says only whether the platform is held.

The sign-in page asks the same question and shows a notice when the platform is held. Users can still sign in. They then
land on the Maintenance page, or, for the landlord, on the Platform hold page.

### The menu while held

While the platform is held the menu is cut to Administration, the Platform hub and its two pages: Platform hold and
Environment settings, with sign out in the account menu. A user who is not the landlord has no menu, only the
Maintenance page with its sign out. Search, the notification bell and the Ask Jooby launcher are hidden, because each
would call an endpoint that is closed. The rest of the application stays closed to a landlord too, so that nothing else
can reach a store. Environment settings stays open because the move of a store needs it in the middle of the hold.

## Moving the Postgres database

Use this to move the database to a new server or a new database.

1. Stop what the hold cannot stop. The hold covers the nodes of the platform and `Jube.Monitoring`, which skips its
   samples by itself. It does not cover the process engine (Fluxnova), which shares the main Postgres in its own schema,
   `fluxnova`, and runs its own job executor, the R sandbox, the OpenTelemetry listener, `Jube.CLI`, the backup schedule
   (pgBackRest) or any other client of the database. Stop each of them, or accept that they will write to the old
   database.
2. Hold the platform, with a reason.
3. Wait until the Platform hold page says that every node is quiesced and it is safe to migrate.
4. Copy the database. The copy must carry the platform hold row as it is now, held, so take the copy after the hold. A
   template copy (`CREATE DATABASE ... TEMPLATE ...`) needs every other session closed, so stop other clients or end
   them. Include the Fluxnova schema if it shares the database. Leave the old database as it is, or make it read-only.
   Never edit it.
5. On the Environment settings page, open `ConnectionString` and set its override to the connection string of the new
   database, with Apply to every instance on, or once for each instance. Do the same for `ReportConnectionString` when
   it names the same database. The page reads and writes the old database until the nodes have moved.
6. Wait one refresh, 15 seconds by default (`EnvironmentSettingRefreshSeconds`). Each node reads its override set under
   the old connection string, swaps once, clears all of its pooled connections to the database, writes its whole set of
   settings into the new database at their original versions, and its hold monitor writes its node row to the new
   database. A node that has switched reads the platform as held from the new database, and stays held until it is
   released there. A node that failed to switch still reads held from the old database.
7. Check that every node has switched. The Platform hold page now reads the new database, so every node should appear on
   it with its row. A node that is missing has not switched.
8. Release the hold on the Platform hold page. This writes the platform hold row in the new database. The row in the old
   database stays held and is no longer read.
9. Change the connection string in the deployment: the compose file, the Helm values or the environment. The override is
   applied only after a node has booted, and a node that restarts first connects with whatever the deployment says.
10. Give the separate processes the new connection string by their own settings: `Jube.Monitoring` (its own
    `ConnectionString`, read once at its start), the process engine (`SPRING_DATASOURCE_URL`,
    `SPRING_DATASOURCE_USERNAME` and `SPRING_DATASOURCE_PASSWORD` in the compose files), the OpenTelemetry listener and
    the R sandbox if either is given a database setting, and `Jube.CLI`. Then start them again.

What takes effect without a restart is every read of `ConnectionString` or `ReportConnectionString` in the application,
the engine and the services, at the time of use: the cache service, the payload repositories, the RESP hash offload, the
inbound queue consumer, the Advanced Analytics worker, the OpenTelemetry exclude and log counter caches, the Ask Jooby
settings, the metric and log samplers, the process step executors, the engine report connection, the schema snapshot
cache and the jobs. Connections that are open and in use are not killed by the pool clear. They finish and are not used
again, so a long query already running finishes on the old database.

What does not change at once: `MigrationConnectionString` and `PurgeConnectionString` are read when used, but a change
to them does not clear the pools. The HTTP headers kept in the database are read once at boot, so if the new database
holds different rows they apply only after a restart. The wait for a hold at boot uses the deployment value. Ask Jooby
conversations are built for each run and keep the string for that run only.

## Moving the RESP cache to another server

Use this to move to a new RESP server, such as a Redis server on another host.

1. Hold the platform, with a reason, and wait until every node is quiesced. The platform does not check that the hold is
   on before it switches a cache connection, so hold first.
2. Copy every key of the logical database from the old server to the new one, with the time to live each key still has,
   and check the copy, using `Jube.CLI` as set out below. The logical database is the `defaultDatabase` of the
   connection string. The platform copies no data and writes nothing to either server during the move, so the copy is
   yours to do. The new database must be empty.
3. On the Environment settings page, set the override of `RespConnectionString` to the connection string of the new
   server, for every instance. Every node must be given the override, because a node reads only its own, so use Apply to
   every instance, or set it on each instance in turn.
4. Wait one refresh, 15 seconds by default. Each node connects to the new server first, directly or through Sentinel, on
   the same path as at start, and reads the Sentinel timeout, retry, reconnect delay and fail fast settings fresh. It
   then subscribes every channel on it again, swaps to it, empties its local payload cache, and closes the old
   connection two seconds later.
5. Look in the log of every node for the information line `Cache RESP: the connection now points at the new RESP server`
   before you release. Do not make the old server read-only until every node has switched.
6. Release the hold.
7. Change the connection string in the deployment: the compose file, the Helm values or the environment, before the next
   restart.
8. Reconfigure what the platform does not do for itself: the compose and Helm environment for the cache
   (with [RESP high availability](../RespHighAvailability/index.html), see moving to another cluster there), and
   `Jube.LoadTest` if it is used, which has its own `RespConnectionString`.

A Redis DUMP cannot be restored into every RESP server. Where the payload formats differ, `RESTORE` fails with
`ERR DUMP payload version or checksum are wrong`, and some servers support `RESTORE` for strings only and refuse the
`REPLACE` option. `Jube.CLI` copies the keys by type with their time to live instead. The key types the platform uses
are string, hash, set and sorted set, and there are no streams or scripts. The CLI reads each key in pages with the
command for its type, writes it to the new server with the matching command, and sets the expiry from the time that
remained on the old key. Keys without an expiry are written without one. The commands the platform issues, and `SELECT`,
pattern subscriptions, hashes, sets, sorted sets and expiry, work unchanged against Garnet.

The runbook for step 2, with the platform held and quiesced, is:

1. Copy, with both connection strings in the format of `RespConnectionString`, each with its `defaultDatabase`. The copy
   refuses a target that is not empty, never flushes either server, only reads the old one, and verifies the copy as its
   last step. It exits with 0 only if every key was copied and verified.

```shell
.Jube.CLI -rsc "old-server:6379,defaultDatabase=1" -rtc "new-server:6379,defaultDatabase=1" -rmc
```

2. Verify on its own, any time before the cut over, and write the full list of mismatches, if any, to a file. It is read
   only on both servers.

```shell
.Jube.CLI -rsc "old-server:6379,defaultDatabase=1" -rtc "new-server:6379,defaultDatabase=1" -rrf /var/tmp/resp-verify.tsv -rmv
```

3. Record the `Source keyspace digest` and the `Target keyspace digest` that the verify prints, with the key counts by
   type and the date. They must be equal, and the last line must be `RESP VERIFY PASS`. Any other result is a failure to
   resolve before the override of `RespConnectionString` is set in step 3 above. The full list of mismatches is in the
   report file. A copy to a target that already holds keys, such as a second attempt, needs `-rov`, which replaces each
   key that exists on both sides whole.

The functions, the rules for the time to live and what verify compares are
in [CLI RESP Key Migration](../../../Concepts/CLI/RespKeyMigration/index.html). A key of a type the CLI does not copy is
named and fails the copy, and a Redis cluster is not supported.

If the new server cannot be reached, or refuses the subscriptions, the node keeps using the old connection and keeps
running on the old server. It logs one error for each attempt, naming the type of the exception and never the connection
string or the message, and tries again every 15 seconds up to 20 times, about five minutes, while the setting still
holds the value it is trying. It stops early if the setting is changed to something else, and logs one last error at the
limit. After the limit, set the override to another value and then back, or restart the node. A node that cannot reach
the new server stays on the old one, so a mixed fleet is possible, which is why step 5 checks every node.

What still needs a restart after a RESP move:

| What                                          | Why                                                                                                                                                                                                                                               |
|-----------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| The key ring of the data protection backplane | When `DataProtectionRespBackplane` is True it has its own connection, made at start, and keeps the key ring in the old server until the node restarts.                                                                                            |
| OpenTelemetry spans for the cache             | The instrumentation is attached once, to the first connection, so spans for the cache stop after a move.                                                                                                                                          |
| The other RESP settings read once at start    | `RespMessagePackCompression`, `RespStorePayloadCountsAndBytes`, `RespPublishSubscribeEvents`, `RespHsetOffloadToPostgres`, `LocalCache`, `LocalCacheFill`, `LocalCacheBytes`, `RespBackplane`, `CallbackTimeout` and `ActivationRuleIdempotency`. |

A reconnect with no hold has no pause: the operations in flight on the old connection get two seconds to finish and
later ones on it fail, while new operations use the new server from the swap. That is why the runbook holds first.

## Releasing a hold when the page cannot be used

The hold is released from the Platform hold page. Two situations leave no page to release from.

If every node is restarted while the platform is held, each node waits at the start of its boot, before it starts
anything, and polls the switch. No node is serving pages, so there is nothing to sign in to. If no landlord can sign in
for any other reason, the same applies. Release it with one statement against the database the nodes read:

```sql
update "PlatformHold"
set "Held" = false,
    "Version" = "Version" + 1,
    "UpdatedDate" = (now() at time zone 'utc'),
    "UpdatedUser" = 'Operator'
where "Id" = (select min("Id") from "PlatformHold");
```

Each waiting node sees the release within its poll interval and carries on starting. The change does not appear in the
history of holds unless a row is added by hand. To record it, add one after the update:

```sql
insert into "PlatformHoldVersion" ("PlatformHoldId", "Held", "Reason", "Version", "CreatedDate", "CreatedUser")
select "Id", false, null, "Version", (now() at time zone 'utc'), 'Operator'
from "PlatformHold"
order by "Id"
limit 1;
```

The same statement releases a hold held in a database a node still reads after a move that went wrong. Run it against
the database that the nodes read, which after a successful move is the new one.

A node that boots while the platform is held starts nothing and writes a warning that it is waiting on the platform
hold. A database in which the table does not exist yet, as before the migration that adds it, counts as not held.

## Never restart a held node

Parked requests and everything waiting in memory live only in the process. A restart loses them: the transactions parked
at the gate, and any message delivered by RabbitMQ and acknowledged on delivery. Messages on
the [message queues](../../../Concepts/Architecture/index.html#message-queues) are held in Resp and are not lost; a
batch a stopped node had not acknowledged is returned to its queue after the release. Stopping a held node never touches
a store: the archiver, case creation, tagging, the asynchronous correlation, the queue relays, the final flushes of the
application log and the web application firewall, the Advanced Analytics shutdown grace, the release of Ask Jooby runs
and the retirement of the model synchronisation node are all skipped, and each logs once that the drain on stop was
skipped because the platform is held. The node's row in the synchronisation status table is not retired and ages out.
The node's row in the platform hold nodes list is still marked stopped, with a short timeout and without ever failing
the stop, because that is one small write that does not wait on anything held. A stopping held node also does not wait
for requests to drain, because parked requests would block it for ever, and every parked wait ends at the stop.

So release first, or accept the loss of those items.

## Limits

| Limit                                                                       | What to do                                                                                                                                                                                                                                                                                                                                                                                                                        |
|-----------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| The hold is cooperative.                                                    | A task finishes the statement it is in before it parks. Quiesced on every node is the signal that the work has stopped. Do not start before it.                                                                                                                                                                                                                                                                                   |
| Separate processes are outside the hold.                                    | Stop the process engine (Fluxnova), the R sandbox, the OpenTelemetry listener, backups and any other client of the stores, and reconfigure them afterwards. `Jube.Monitoring` skips its samples by itself within one sampling interval, 60 seconds by default. [RESP high availability](../RespHighAvailability/index.html), Patroni, etcd and the backup schedule act on the stores on their own and are the operator's to stop. |
| Pages, API calls and Ask Jooby are turned away.                             | They return the maintenance response. Pages open in other tabs receive no live updates, because change notifications to the cache are skipped while held, and are in maintenance anyway. Ask Jooby runs already running wait between steps.                                                                                                                                                                                       |
| Behind HAProxy a request parked beyond 30 seconds gets 504.                 | The transaction is still processed on the release. The caller should send the request again, which is safe because of idempotency.                                                                                                                                                                                                                                                                                                |
| RabbitMQ closes a channel with an unacknowledged delivery after 30 minutes. | The notifications, webhooks and processes consumers acknowledge on delivery, and the inbound queue consumer is cancelled during the hold, so a hold that lasts longer than this is for the operator to judge. A claim on the inbound queue reappears after 120 seconds if the node that took it is gone.                                                                                                                          |
| A held platform is not a maintenance mode for the application.              | The hold is for moving a store. Use it for as short a time as the move needs.                                                                                                                                                                                                                                                                                                                                                     |

Related settings are `PlatformHoldPollMilliseconds` (how often a node reads the switch, 2000 by default; 0 or less
switches the monitor off and skips the read at boot, which is meant for test hosts) and
`EnvironmentSettingRefreshSeconds` (how often a node applies its overrides, 15 by default), both
in [Environment Variables](../../../Concepts/EnvironmentVariables/index.html).
