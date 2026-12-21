---
layout: default
title: Resp Schema
nav_order: 1
parent: Cache
grand_parent: Concepts
---

# Resp Schema

As introduced in the architecture section of this documentation, the real-time performance of the platform is in large
part owing to the use of a Remote Key Value \ Data Structure Pair data store, henceforth Resp, which implies any server
speaking the RESP protocol (Redis being the server provided in the Docker Compose file and the only server supported,
see [Garnet](../../Architecture/index.html#garnet)). A Key Value Pair data store at first pass might appear analogous to
a Relational Database Management System (RDBMS). However, given the inability to query, as data can only be accessed via
known keys, significant thought needs to be given to schema.

The Resp Schema set out in Jube uses five data types:

| Data type  | Use in Jube                                                                                                                                                                  |
|------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| String     | One item under one key: each cached payload, invoke idempotency record and queued message body. Strings are the largest values, and are held in memory like every other key. |
| List       | The message queues.                                                                                                                                                          |
| Set        | Journals and registries of keys.                                                                                                                                             |
| Sorted Set | Indexes that keep a prescribed order, used to read by range.                                                                                                                 |
| Hash Table | Field and value pairs under one key.                                                                                                                                         |

A list, set, sorted set or hash is a single object, which is held in memory.

## Key structure

The components of a key are separated with a colon (i.e., :). Most key segments begin with a tenant identifier
immediately following the prefix (e.g., ReferenceDate:1, where 1 is the tenant identifier). Guids in keys are written
without their hyphens.

Having processed transactions for the default model, where the tenant identifier is 1, the EntityAnalysisModelGuid is
90c425fd-101a-420b-91d1-cb7a24a969cc and AccountId is a Search Key, keys such as the following are found (the Guids of
individual transactions and counters being abbreviated):

```text
Strings
  Payload:1:90c425fd101a420b91d1cb7a24a969cc:856a59e61a43...
  InvokeIdempotency:1:90c425fd101a420b91d1cb7a24a969cc:1EB06E53506A...
  Mq:{1:90c425fd101a420b91d1cb7a24a969cc}:Archive:Body:df614b0b59c9...

Lists
  Mq:{1:90c425fd101a420b91d1cb7a24a969cc}:Archive
  Mq:{1}:Tag

Sets
  PayloadJournal:1:90c425fd101a420b91d1cb7a24a969cc:856a59e61a43...

Sorted Sets
  Journal:1:90c425fd101a420b91d1cb7a24a969cc:AccountId:Test2
  ReferenceDate:1:90c425fd101a420b91d1cb7a24a969cc
  ReferenceDateLatest:1:90c425fd101a420b91d1cb7a24a969cc:AccountId

Hash Tables
  ReferenceDateLatest:1:90c425fd101a420b91d1cb7a24a969cc
  PayloadBytes:1
  PayloadCount:1
  PayloadLatest:1:90c425fd101a420b91d1cb7a24a969cc:AccountId
  ReferenceDate:1
  Sanction:1:90c425fd101a420b91d1cb7a24a969cc
  TtlCounter:1:90c425fd101a420b91d1cb7a24a969cc:4d3deb06709a44b...:AccountId
  TtlCounterEntry:1:90c425fd101a420b91d1cb7a24a969cc:4d3deb06709a44b...:AccountId:Test2
```

## Prefixes

The prefixes are described in the following table:

| Prefix                            | Type       | Key Structure                                                                                                                             | Description                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   |
|-----------------------------------|------------|-------------------------------------------------------------------------------------------------------------------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| PayloadJournal                    | Set        | PayloadJournal:TenantRegistryId:EntityAnalysisModelGuid:EntityAnalysisModelInstanceEntryGuid                                              | For a given EntityAnalysisModelInstanceEntryGuid a journal of the ledgers referencing the payload, each member being an EntityAnalysisRequestXpathSearchKeyName and EntityAnalysisRequestXpathSearchKeyNameValue combination. This set is important for deletion of payload items to ensure that the references to the payload data are removed from the ledgers referencing it.                                                                                                                                                                                                                                                                                              |
| Journal                           | Sorted Set | Journal:TenantRegistryId:EntityAnalysisModelGuid:EntityAnalysisRequestXpathSearchKeyName:EntityAnalysisRequestXpathSearchKeyNameValue     | Jube aggregates for EntityAnalysisRequestXpathSearchKeyName, for example all transactions for a given account identifier or IP. This sorted set maintains a list of payload references for a given EntityAnalysisRequestXpathSearchKeyName and EntityAnalysisRequestXpathSearchKeyNameValue combination, preserving the order by reference date.                                                                                                                                                                                                                                                                                                                              |
| ReferenceDate                     | Sorted Set | ReferenceDate:TenantRegistryId:EntityAnalysisModelGuid                                                                                    | For each EntityAnalysisModelGuid, a record of its EntityAnalysisModelInstanceEntryGuid alongside its reference date in sorted order. This sorted set is important to identify the current reference date prevailing for an EntityAnalysisModelGuid, with that value being offset and used for delete processing.                                                                                                                                                                                                                                                                                                                                                              |
| ReferenceDateLatest               | Sorted Set | ReferenceDateLatest:TenantRegistryId:EntityAnalysisModelGuid:EntityAnalysisRequestXpathSearchKeyName                                      | For each EntityAnalysisRequestXpathSearchKeyNameValue (e.g., AccountId of 123456) an ordered list of the latest payload reference date available. This sorted set is used as an access path to the ledgers in conjunction with the ReferenceDateLatest Hash Table below as an alternative to a scan. The payload latest is important for EntityAnalysisRequestXpathSearchKeyNameValue evaluation as it helps navigate to the distinct values stored for the EntityAnalysisRequestXpathSearchKeyNameValue. The serialised object also stores important metadata such as the update time to avoid reevaluation of a EntityAnalysisRequestXpathSearchKeyNameValue given no beta. |
| ReferenceDateLatest               | Hash Table | ReferenceDateLatest:TenantRegistryId:EntityAnalysisModelGuid                                                                              | Renamed from the legacy LatestCount prefix (migration RenameLatestCountInRedisToReferenceDateLatest). For each EntityAnalysisRequestXpathSearchKeyName, maps to the timestamp it was most recently touched, which is to say not a count, despite the legacy name. Used as an access path, to identify which EntityAnalysisRequestXpathSearchKeyName values exist for a model, when pruning the ReferenceDateLatest Sorted Sets above for each search key, as an alternative to a scan.                                                                                                                                                                                        |
| Payload                           | String     | Payload:TenantRegistryId:EntityAnalysisModelGuid:EntityAnalysisModelInstanceEntryGuid                                                     | The full payload of one transaction, an optimised MessagePack binary serialisation, and the largest part of the cache by volume. Referenced by several other structures. It has no time to live and is deleted by payload pruning.                                                                                                                                                                                                                                                                                                                                                                                                                                            |
| PayloadBytes                      | Hash Table | PayloadBytes:TenantRegistryId                                                                                                             | Information only and relating to the total stored bytes for a model for the purpose of identifying usage in a multi tenancy environment without necessitating a scan. Maintained only where the RespStorePayloadCountsAndBytes environment variable is True, it being False by default.                                                                                                                                                                                                                                                                                                                                                                                       |
| PayloadCount                      | Hash Table | PayloadCount:TenantRegistryId                                                                                                             | Information only and relating to the total stored payload entries for a model for the purpose of identifying usage in a multi tenancy environment without necessitating a scan. Maintained only where the RespStorePayloadCountsAndBytes environment variable is True, it being False by default.                                                                                                                                                                                                                                                                                                                                                                             |
| PayloadLatest                     | Hash Table | PayloadLatest:TenantRegistryId:EntityAnalysisModelGuid:EntityAnalysisRequestXpathSearchKeyName                                            | For a EntityAnalysisRequestXpathSearchKeyName a contractless serialised MessagePack object, for each EntityAnalysisRequestXpathSearchKeyNameValue, containing various information about the latest payload, via a reference to the payload data, including its most recent updated date which is used in abstraction rule caching for calculating time to live and reclassification status (reserved). In practice, only the updated date is read.                                                                                                                                                                                                                            |
| ReferenceDate                     | Hash Table | ReferenceDate:TenantRegistryId                                                                                                            | For an EntityAnalysisModelGuid the current reference date being used for processing and offsetting, used as an access path for Payload deletions.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                             |
| Sanction                          | Hash Table | Sanction:TenantRegistryId:EntityAnalysisModelGuid                                                                                         | For a given EntityAnalysisModelGuid, a cache of sanctions lookups to avoid burdensome Levenshtein Distance algorithm calculations, albeit subject to an expiration in online processing. Uses the search string (i.e. Robert Mugabe) in composite with the matching variant and the distance prescribed (i.e. 2). Returning a MessagePack contractless serialisation including the computed value from the Levenshtein Distance algorithm recall and the updated date for use in expiry in online processing.                                                                                                                                                                 |
| TtlCounter                        | Hash Table | TtlCounter:TenantRegistryId:EntityAnalysisModelGuid:TtlCounterGuid:TtlCounterGroupingFieldName                                            | For a Time to Live Counter TtlCounterGroupingFieldName, the current counter value for a given TtlCounterGroupingFieldNameValue.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               |
| TtlCounterEntry                   | Hash Table | TtlCounterEntry:TenantRegistryId:EntityAnalysisModelGuid:TtlCounterGuid:TtlCounterGroupingFieldName:TtlCounterGroupingFieldNameValue      | To facilitate the deprecation of Time to Live Counters, grouping by a given date resolution, the number of incrementation for the date resolution, for a given TtlCounterGroupingFieldName and TtlCounterGroupingFieldNameValue combination. Used for the deprecation of counters in the TtlCounter prefixed data structure on expiry.                                                                                                                                                                                                                                                                                                                                        |
| TtlCounterEntryExpiry             | Sorted Set | TtlCounterEntryExpiry:TenantRegistryId:EntityAnalysisModelGuid:TtlCounterGuid:TtlCounterGroupingFieldName                                 | An index of the TtlCounterEntry structure above, ordered by the date resolution, each member being the date resolution in composite with the TtlCounterGroupingFieldNameValue. Used as an access path to the entries falling due for deprecation, as an alternative to a scan.                                                                                                                                                                                                                                                                                                                                                                                                |
| Abstraction                       | Hash Table | Abstraction:TenantRegistryId:EntityAnalysisModelGuid:EntityAnalysisRequestXpathSearchKeyName:EntityAnalysisRequestXpathSearchKeyNameValue | For an EntityAnalysisRequestXpathSearchKeyName and EntityAnalysisRequestXpathSearchKeyNameValue combination, the value of each Abstraction Rule, by its name, having been computed in advance by the Search Key Cache rather than online in real-time model invocation.                                                                                                                                                                                                                                                                                                                                                                                                       |
| LruJournal                        | Sorted Set | LruJournal:TenantRegistryId:EntityAnalysisModelGuid                                                                                       | On each recall of a Journal key, the key is stored alongside the system date in a sorted set for use in the warming of the local LRU cache, having the effect of warming the most recently used payload data, on the basis that for each Journal all Payload data is returned for the references held in it. Entries older than LruJournalMaxAgeInterval and LruJournalMaxAgeValue taken together are pruned by a dedicated background task on the WaitLruJournalPrune interval, as described in [Local LRU Cache](../LocalLruCache/index.html).                                                                                                                              |
| ActivationCaseIdempotency         | Set        | ActivationCaseIdempotency:TenantRegistryId:EntityAnalysisModelGuid:ActivationRuleGuid                                                     | Subject to the ActivationRuleIdempotency environment variable, which is False by default, the set of EntityAnalysisModelInstanceEntryGuid values for which this Activation Rule has already created a Case, so Case Creation is applied at most once for a transaction where a live request is retried. It plays no part in reprocessing, which never creates a Case.                                                                                                                                                                                                                                                                                                         |
| ActivationNotificationIdempotency | Set        | ActivationNotificationIdempotency:TenantRegistryId:EntityAnalysisModelGuid:ActivationRuleGuid                                             | The same idempotency mechanism as ActivationCaseIdempotency, guarding Notification dispatch instead of Case Creation.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                         |
| TtlCounterIdempotency             | Set        | TtlCounterIdempotency:TenantRegistryId:EntityAnalysisModelGuid:TtlCounterGuid                                                             | The same idempotency mechanism again, guarding a TTL Counter increment triggered from an Activation Rule so it is only ever applied once for a transaction where a live request is retried. A replayed transaction never increments a TTL Counter and never reaches this set. Because a member lives only as long as the payload of its transaction, the set could not protect a replay of old transactions in any case.                                                                                                                                                                                                                                                      |
| IdempotencyJournal                | Set        | IdempotencyJournal:TenantRegistryId:EntityAnalysisModelGuid                                                                               | The set of idempotency Set keys (above) that exist for a model, used so that the idempotency records for a transaction can be found and removed when its payload is deleted, rather than needing a scan. Idempotency Set entries have no time to live of their own, as they are only ever removed via this cleanup path when the underlying payload is deleted, so a deployment that never expires payloads will accumulate idempotency keys for as long as the payload itself is retained.                                                                                                                                                                                   |
| InvokeIdempotency                 | String     | InvokeIdempotency:TenantRegistryId:EntityAnalysisModelGuid:RequestHash                                                                    | Subject to the InvokeIdempotency environment variable, which is True by default. The RequestHash is the upper case hexadecimal SHA-256 of a request body exactly as it was received. The value is 25 bytes holding the EntityAnalysisModelInstanceEntryGuid allocated to the request, its state (in flight, completed or failed) and the time it was claimed, followed by the 32 byte SHA-256 of the Idempotency-Key header where the request carried one. The key has no time to live and is written only if it is absent, which is what stops the same body being processed twice. See [Invoke Idempotency](../../API/InvokeIdempotency/index.html).                        |
| InvokeIdempotencyKey              | String     | InvokeIdempotencyKey:TenantRegistryId:EntityAnalysisModelGuid:IdempotencyKeyHash                                                          | The request body hash first sent with an Idempotency-Key header, IdempotencyKeyHash being the upper case hexadecimal SHA-256 of that header. Written only if absent, so that the same key sent with a different body can be refused. It has no time to live and is removed with the InvokeIdempotency record it belongs to.                                                                                                                                                                                                                                                                                                                                                   |
| InvokeIdempotencyReferenceDate    | Sorted Set | InvokeIdempotencyReferenceDate:TenantRegistryId:EntityAnalysisModelGuid                                                                   | An index of the InvokeIdempotency keys above, each member being the request body hash scored by the reference date of the request. Used as the access path to remove idempotency records in the same cycle, and against the same threshold, as Payload deletions, including for requests that matched no Gateway Rule and so stored no payload.                                                                                                                                                                                                                                                                                                                               |
| InvokeIdempotencyResponse         | String     | InvokeIdempotencyResponse:TenantRegistryId:EntityAnalysisModelGuid:EntityAnalysisModelInstanceEntryGuid                                   | The response returned for a request and its content type, kept for InvokeIdempotencyResponseRetentionSeconds so that a duplicate arriving shortly afterwards is answered with the original response. Expires on its own.                                                                                                                                                                                                                                                                                                                                                                                                                                                      |
| InvokeIdempotencyTakeover         | String     | InvokeIdempotencyTakeover:TenantRegistryId:EntityAnalysisModelGuid:RequestHash:ClaimedAt                                                  | A short lived lock, set only if absent, that allows exactly one retry to take over a request that failed or whose node stopped before finishing. Expires after InvokeIdempotencyInFlightLeaseSeconds.                                                                                                                                                                                                                                                                                                                                                                                                                                                                         |

In the current release of Jube, Latest values are maintained on a largely informational basis but are reserved for
future use in payload reclassification.

The values under the Payload prefix can be subject to compression based on the RespMessagePackCompression environment
variable, in which case LZ4 Block Array Compression will be used. While LZ4 compression is extremely fast and introduces
only negligible overhead, for a small payload, there is scant compression benefit.

## Message queues

Work that follows a response is held in Resp until an instance has done it, as described
in [Message Queues](../../Architecture/index.html#message-queues). Queue is one of Archive, Case, ActivationWatcher,
Notification, Webhook, Process, Tag, AsyncInvoke, Graph and HoldLeg. Each queue has one list for each tenant and model,
except Tag, which has one for each tenant.

| Key                                                                               | Type   | Lifetime                                | Description                                                                                              |
|-----------------------------------------------------------------------------------|--------|-----------------------------------------|----------------------------------------------------------------------------------------------------------|
| Mq:{TenantRegistryId:EntityAnalysisModelGuid}:Queue                               | List   | While messages wait                     | The identifiers of the messages waiting, oldest at the head. The tag queue is Mq:{TenantRegistryId}:Tag. |
| Mq:{TenantRegistryId:EntityAnalysisModelGuid}:Queue:Body:MessageId                | String | Until acknowledged                      | One message in MessagePack, compressed according to RespMessagePackCompression.                          |
| Mq:{TenantRegistryId:EntityAnalysisModelGuid}:Queue:Processing:ConsumerId:BatchId | List   | Until acknowledged or returned          | The identifiers of one batch an instance has taken.                                                      |
| Mq:Processing                                                                     | Set    | Permanent                               | The names of the processing lists in use.                                                                |
| Mq:Consumer:ConsumerId                                                            | String | Expires after 60 seconds unless renewed | The heartbeat of one instance. The batches of a consumer with no heartbeat are returned to their lists.  |

For the tag queue the body and processing keys likewise carry {TenantRegistryId} alone. The braces are a cluster hash
tag: the list, bodies and processing lists of one queue share a slot, which the transactions and multiple key commands
on them require. The queue keys have no time to live other than the heartbeat. Queues are always held in Resp, whatever
RespHsetOffloadToPostgres says.

The Payload and InvokeIdempotency keys carry no hash tag, so the items of one model are spread over the slots of a
cluster, and they are read and deleted by one command for each key.

## Other keys and channels

Beyond the structures supporting model invocation set out above, a small number of keys serve the application as a
whole, several of them standing outside the convention of a tenant identifier following the prefix:

| Prefix                        | Type       | Key Structure                                               | Description                                                                                                                                                                                       |
|-------------------------------|------------|-------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| ActivationWatcherLastLocation | String     | ActivationWatcherLastLocation:TenantRegistryId:Key:KeyValue | The latitude, longitude and time at which the Key and KeyValue of an activation was last dispatched to the Activation Watcher, retained for 14 days. The KeyValue is truncated to 256 characters. |
| RateLimit                     | Hash Table | RateLimit:RateLimitName:SourceKey                           | The count of requests for a source inside the window of a named rate limit, the key expiring at the end of the window.                                                                            |
| WireReplay                    | String     | WireReplay:Fingerprint                                      | A marker that an encrypted request envelope has already been received, expiring after the retention period, such that the same envelope cannot be replayed.                                       |
| ClientBlob                    | String     | ClientBlob:ContentHash                                      | One file of a built user interface, shared by the builds that hold it. A file held by no retained build is expired.                                                                               |
| ClientBuild                   | Hash Table | ClientBuild:BuildId                                         | The files of one published build of the user interface, each path mapped to the hash of its ClientBlob. The newest two builds are retained.                                                       |
| ClientBuild:Index             | Hash Table | ClientBuild:Index                                           | The published builds and when each was published.                                                                                                                                                 |
| ClientBuild:Target            | String     | ClientBuild:Target                                          | The identifier of the build to be served.                                                                                                                                                         |
| Jube:DataProtection:Keys      | List       | Jube:DataProtection:Keys                                    | The data protection key ring, only where DataProtectionRespBackplane is True.                                                                                                                     |
| RespWritablePrimaryProbe      | String     | RespWritablePrimaryProbe                                    | Written at start up to check that the server accepts writes, expiring after 60 seconds.                                                                                                           |

The Publish \ Subscribe functionality of Resp is used also, on channels that follow the same convention of colon
separated segments. The HashSet and HashRemove channels maintain parity of the local LRU cache between instances, and
are set out in [Local LRU Cache](../LocalLruCache/index.html). The remaining channels are
ActivationWatcher:TenantRegistryId, relaying Activation Rule matches to the Activation Watcher, CallbackSet and CallbackRemove, relaying
the responses of asynchronous model invocation between instances, UserRegistryApiKeySet and UserRegistryApiKeyRemove,
relaying changes to API Keys between instances, and jube:svc-change:TenantRegistryId, relaying changes of records to
open pages.

## What stays in memory

On Redis every key, strings included, is held in memory under `maxmemory` with `maxmemory-policy noeviction`, so the
memory of the server is sized for the whole of the longest outage the queues are to ride out, and at the limit a write
is refused instead of a key being evicted. Nothing moves to disk: the Append Only File exists for recovery only.
Spilling the strings (Payload, InvokeIdempotency and message bodies) to disk is an ambition described
under [Garnet](../../Architecture/index.html#garnet).

## Optional Postgres offload for Hash Table writes

The Hash Table structures above are, by default, all backed by Resp. Setting the RespHsetOffloadToPostgres environment
variable to True, it being False by default, redirects Hash Table reads and writes to a Postgres table, CacheSetHash,
instead of Resp, and with them the Payload, InvokeIdempotency and InvokeIdempotencyKey strings, which are then held as
one row each, the key without its last segment being Key and the last segment Field. This is a global switch, rather
than a choice for each structure.

CacheSetHash is hash-partitioned by Key into four partitions, with a composite primary key on (Key, Field) and a
covering index over (Key, Field) including ByteValue, IntValue, FloatValue and Deleted, so that point lookups are
satisfied entirely from the index without a heap fetch. Byte-array values (serialised payloads and similar) are stored
in ByteValue, whereas numeric increments and decrements, the common case for counters, are stored in IntValue or
FloatValue and applied as a single atomic statement, as follows:

The application database role has no DELETE grant, so removing a hash field (HDEL) is logical: the row is marked Deleted
and its values are emptied, every read filters on Deleted = 0, and setting or incrementing the field again revives the
row. Deleted rows are small and are never removed by the application. Only the retention purge removes them, and only
when EnableRetentionPurge is True and RetentionPurgeDryRun is False, which is not so by default, so with
RespHsetOffloadToPostgres True the table grows without bound and reads of a key slow with every row ever written under
it. The engine logs a warning at start up when RespHsetOffloadToPostgres is True and the retention purge is not deleting
for real.

```sql
INSERT ... ON CONFLICT DO UPDATE SET value = COALESCE(value, 0) + @increment
```

This avoids the chain of casts, from byte array to number and back, that an equivalent of the numeric HINCRBY command
would otherwise need were the value stored as serialised bytes.

This is a genuine architectural choice between two backends for the same data, and the right default depends on the
relative headroom of Resp against Postgres in the deployment. Benchmarking on representative production hardware is
advised before enabling the offload for a production workload, keeping in mind that the benchmarking carried out in
development was on a laptop rather than server-grade hardware.

The most common scenario for offloading Hash Tables to Postgres is where memory resources are highly constrained,
especially in cloud environments, given an asymmetry between compute provisioning (Jube does not need much) and memory
availability (Jube needs a lot in the absence of offloading) in stock images. The trade comes down to a reluctance to
pay a premium for RAM, where compute is comparatively cheap. On decent quality SSD's, while response times vary a bit
more, the performance degradation is not materially different, and response times tend to be perfectly acceptable (i.e.
there is not a deal of difference between a 10ms response and a 30ms response time in practical terms).
