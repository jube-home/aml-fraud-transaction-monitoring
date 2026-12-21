---
layout: default
title: Cache Tables
nav_order: 12
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Cache Tables

Cache tables written by the engine, the removal batches that trim them and the local cache instances. The Cache area of the database schema has 23 tables.

## Cache table list

- [CacheAbstraction](CacheAbstraction.md): Postgres backed store for abstraction values keyed by search key and value, used where Redis is not the cache.
- [CachePayload](CachePayload.md): Postgres backed store of recent request payloads keyed by model and entry, used where Redis is not the cache and read when a rule needs history for the same entity.
- [CachePayloadLatest](CachePayloadLatest.md): The most recent payload per entry key value for a model, which is what a rule reads when it needs only the latest state of an entity rather than its history.
- [CachePayloadLatestRemovalBatch](CachePayloadLatestRemovalBatch.md): One run of the background job that expires latest payload entries for a model, recording what the run found and when it finished.
- [CachePayloadLatestRemovalBatchEntry](CachePayloadLatestRemovalBatchEntry.md): The individual entries one latest payload removal batch expired.
- [CachePayloadLatestRemovalBatchResponseTime](CachePayloadLatestRemovalBatchResponseTime.md): Timing of each cache operation a latest payload removal batch performed, by task type, which is how the cost of expiry is attributed.
- [CachePayloadRemovalBatch](CachePayloadRemovalBatch.md): One run of the background job that expires payload history for a model, recording what the run found and when it finished.
- [CachePayloadRemovalBatchEntry](CachePayloadRemovalBatchEntry.md): The individual entries one payload removal batch expired.
- [CachePayloadRemovalBatchResponseTime](CachePayloadRemovalBatchResponseTime.md): Timing of each cache operation a payload removal batch performed, by task type.
- [CacheReferenceDate](CacheReferenceDate.md)
- [CacheSanction](CacheSanction.md): Cached sanction match results keyed by the multipart string and the distance threshold they were matched at, so a repeated name does not pay for the Levenshtein search twice.
- [CacheSetHash](CacheSetHash.md): Postgres backed hash and set storage standing in for Redis, partitioned across the CacheSetHash\_0 to CacheSetHash\_3 tables by key.
- [CacheTtlCounter](CacheTtlCounter.md): The current value of each time to live counter for a model, keyed by the counter definition and the data value it counts for.
- [CacheTtlCounterEntry](CacheTtlCounterEntry.md): The individual dated entries behind a time to live counter, which is what allows the counter to be decremented as entries age out rather than recalculated.
- [CacheTtlCounterEntryRemovalBatch](CacheTtlCounterEntryRemovalBatch.md): One run of the background job that ages out time to live counter entries, recording what it found and when it finished.
- [CacheTtlCounterEntryRemovalBatchEntry](CacheTtlCounterEntryRemovalBatchEntry.md): The individual entries one counter removal batch expired, with the decrement applied and the count that remained.
- [CacheTtlCounterEntryRemovalBatchResponseTime](CacheTtlCounterEntryRemovalBatchResponseTime.md): Timing of each cache operation a counter removal batch performed, by task type.
- [HashCacheAssemblyInstance](HashCacheAssemblyInstance.md): The compiled assembly cache held by one engine instance, with how many entries it holds and how many bytes they occupy.
- [HashCacheAssemblyInstanceEntry](HashCacheAssemblyInstanceEntry.md): One compiled assembly in the cache, keyed by the hash of the script that produced it, holding both the source and the compiled binary so a restart need not recompile.
- [HashCacheAssemblyInstanceJournal](HashCacheAssemblyInstanceJournal.md): Periodic samples of an assembly cache's size and count, which is how its growth is seen.
- [LocalCacheInstance](LocalCacheInstance.md): The in process local cache held by one engine instance, with how it filled at startup and its current size against the managed heap.
- [LocalCacheInstanceKey](LocalCacheInstanceKey.md): Per key statistics for one local cache: requests, misses, the cost of going remote on a miss, and the subscription and removal activity behind keeping it coherent.
- [LocalCacheInstanceLru](LocalCacheInstanceLru.md): Periodic samples of a local cache's least recently used accounting: what was requested, added, removed, evicted and updated, in both bytes and count.

## Cache joins

Every declared, mapped or by name join that has a table of the Cache area at either end, child table first:

```text
"CacheAbstraction"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheAbstraction" not readable by dynamic SQL)
"CachePayload"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CachePayload" not readable by dynamic SQL)
"CachePayloadLatest"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CachePayloadLatest" not readable by dynamic SQL)
"CachePayloadLatestRemovalBatchEntry"."CachePayloadLatestRemovalBatchId" = "CachePayloadLatestRemovalBatch"."Id" (declared, many to one, "CachePayloadLatestRemovalBatchEntry" not readable by dynamic SQL, "CachePayloadLatestRemovalBatch" not readable by dynamic SQL)
"CachePayloadLatestRemovalBatchResponseTime"."CachePayloadLatestRemovalBatchId" = "CachePayloadLatestRemovalBatch"."Id" (declared, many to one, "CachePayloadLatestRemovalBatchResponseTime" not readable by dynamic SQL, "CachePayloadLatestRemovalBatch" not readable by dynamic SQL)
"CachePayloadRemovalBatchEntry"."CachePayloadRemovalBatchId" = "CachePayloadRemovalBatch"."Id" (declared, many to one, "CachePayloadRemovalBatchEntry" not readable by dynamic SQL, "CachePayloadRemovalBatch" not readable by dynamic SQL)
"CachePayloadRemovalBatchResponseTime"."CachePayloadRemovalBatchId" = "CachePayloadRemovalBatch"."Id" (declared, many to one, "CachePayloadRemovalBatchResponseTime" not readable by dynamic SQL, "CachePayloadRemovalBatch" not readable by dynamic SQL)
"CacheReferenceDate"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheReferenceDate" not readable by dynamic SQL)
"CacheSanction"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheSanction" not readable by dynamic SQL)
"CacheTtlCounter"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheTtlCounter" not readable by dynamic SQL)
"CacheTtlCounter"."EntityAnalysisModelTtlCounterId" = "EntityAnalysisModelTtlCounter"."Id" (by name, many to zero or one, "CacheTtlCounter" not readable by dynamic SQL)
"CacheTtlCounterEntry"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheTtlCounterEntry" not readable by dynamic SQL)
"CacheTtlCounterEntry"."EntityAnalysisModelTtlCounterId" = "EntityAnalysisModelTtlCounter"."Id" (by name, many to zero or one, "CacheTtlCounterEntry" not readable by dynamic SQL)
"CacheTtlCounterEntryRemovalBatchEntry"."CacheTtlCounterEntryRemovalBatchId" = "CacheTtlCounterEntryRemovalBatch"."Id" (declared, many to one, "CacheTtlCounterEntryRemovalBatchEntry" not readable by dynamic SQL, "CacheTtlCounterEntryRemovalBatch" not readable by dynamic SQL)
"CacheTtlCounterEntryRemovalBatchResponseTime"."CacheTtlCounterEntryRemovalBatchId" = "CacheTtlCounterEntryRemovalBatch"."Id" (declared, many to one, "CacheTtlCounterEntryRemovalBatchResponseTime" not readable by dynamic SQL, "CacheTtlCounterEntryRemovalBatch" not readable by dynamic SQL)
"HashCacheAssemblyInstanceEntry"."HashCacheAssemblyInstanceId" = "HashCacheAssemblyInstance"."Id" (declared, many to zero or one, "HashCacheAssemblyInstanceEntry" not readable by dynamic SQL, "HashCacheAssemblyInstance" not readable by dynamic SQL)
"HashCacheAssemblyInstanceJournal"."HashCacheAssemblyInstanceId" = "HashCacheAssemblyInstance"."Id" (declared, many to zero or one, "HashCacheAssemblyInstanceJournal" not readable by dynamic SQL, "HashCacheAssemblyInstance" not readable by dynamic SQL)
"LocalCacheInstanceKey"."LocalCacheInstanceId" = "LocalCacheInstance"."Id" (declared, many to zero or one, "LocalCacheInstanceKey" not readable by dynamic SQL, "LocalCacheInstance" not readable by dynamic SQL)
"LocalCacheInstanceLru"."LocalCacheInstanceId" = "LocalCacheInstance"."Id" (declared, many to zero or one, "LocalCacheInstanceLru" not readable by dynamic SQL, "LocalCacheInstance" not readable by dynamic SQL)
```

The diagram of the Cache area shows its 23 tables, the 10 joins between them and the 9 joins that leave the area, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    CacheAbstraction["CacheAbstraction (not readable by dynamic SQL)"]
    CachePayload["CachePayload (not readable by dynamic SQL)"]
    CachePayloadLatest["CachePayloadLatest (not readable by dynamic SQL)"]
    CachePayloadLatestRemovalBatch["CachePayloadLatestRemovalBatch (not readable by dynamic SQL)"]
    CachePayloadLatestRemovalBatchEntry["CachePayloadLatestRemovalBatchEntry (not readable by dynamic SQL)"]
    CachePayloadLatestRemovalBatchResponseTime["CachePayloadLatestRemovalBatchResponseTime (not readable by dynamic SQL)"]
    CachePayloadRemovalBatch["CachePayloadRemovalBatch (not readable by dynamic SQL)"]
    CachePayloadRemovalBatchEntry["CachePayloadRemovalBatchEntry (not readable by dynamic SQL)"]
    CachePayloadRemovalBatchResponseTime["CachePayloadRemovalBatchResponseTime (not readable by dynamic SQL)"]
    CacheReferenceDate["CacheReferenceDate (not readable by dynamic SQL)"]
    CacheSanction["CacheSanction (not readable by dynamic SQL)"]
    CacheSetHash["CacheSetHash (not readable by dynamic SQL)"]
    CacheTtlCounter["CacheTtlCounter (not readable by dynamic SQL)"]
    CacheTtlCounterEntry["CacheTtlCounterEntry (not readable by dynamic SQL)"]
    CacheTtlCounterEntryRemovalBatch["CacheTtlCounterEntryRemovalBatch (not readable by dynamic SQL)"]
    CacheTtlCounterEntryRemovalBatchEntry["CacheTtlCounterEntryRemovalBatchEntry (not readable by dynamic SQL)"]
    CacheTtlCounterEntryRemovalBatchResponseTime["CacheTtlCounterEntryRemovalBatchResponseTime (not readable by dynamic SQL)"]
    EntityAnalysisModel
    EntityAnalysisModelTtlCounter
    HashCacheAssemblyInstance["HashCacheAssemblyInstance (not readable by dynamic SQL)"]
    HashCacheAssemblyInstanceEntry["HashCacheAssemblyInstanceEntry (not readable by dynamic SQL)"]
    HashCacheAssemblyInstanceJournal["HashCacheAssemblyInstanceJournal (not readable by dynamic SQL)"]
    LocalCacheInstance["LocalCacheInstance (not readable by dynamic SQL)"]
    LocalCacheInstanceKey["LocalCacheInstanceKey (not readable by dynamic SQL)"]
    LocalCacheInstanceLru["LocalCacheInstanceLru (not readable by dynamic SQL)"]
    CacheAbstraction }o..o| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    CachePayload }o..o| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    CachePayloadLatest }o..o| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    CachePayloadLatestRemovalBatchEntry }o--|| CachePayloadLatestRemovalBatch : "declared, not readable by dynamic SQL"
    CachePayloadLatestRemovalBatchResponseTime }o--|| CachePayloadLatestRemovalBatch : "declared, not readable by dynamic SQL"
    CachePayloadRemovalBatchEntry }o--|| CachePayloadRemovalBatch : "declared, not readable by dynamic SQL"
    CachePayloadRemovalBatchResponseTime }o--|| CachePayloadRemovalBatch : "declared, not readable by dynamic SQL"
    CacheReferenceDate }o..o| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    CacheSanction }o..o| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    CacheTtlCounter }o..o| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    CacheTtlCounter }o..o| EntityAnalysisModelTtlCounter : "by name, not readable by dynamic SQL"
    CacheTtlCounterEntry }o..o| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    CacheTtlCounterEntry }o..o| EntityAnalysisModelTtlCounter : "by name, not readable by dynamic SQL"
    CacheTtlCounterEntryRemovalBatchEntry }o--|| CacheTtlCounterEntryRemovalBatch : "declared, not readable by dynamic SQL"
    CacheTtlCounterEntryRemovalBatchResponseTime }o--|| CacheTtlCounterEntryRemovalBatch : "declared, not readable by dynamic SQL"
    HashCacheAssemblyInstanceEntry }o--o| HashCacheAssemblyInstance : "declared, not readable by dynamic SQL"
    HashCacheAssemblyInstanceJournal }o--o| HashCacheAssemblyInstance : "declared, not readable by dynamic SQL"
    LocalCacheInstanceKey }o--o| LocalCacheInstance : "declared, not readable by dynamic SQL"
    LocalCacheInstanceLru }o--o| LocalCacheInstance : "declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CacheAbstraction", "CachePayload", "CachePayloadLatest", "CachePayloadLatestRemovalBatch", "CachePayloadLatestRemovalBatchEntry", "CachePayloadLatestRemovalBatchResponseTime", "CachePayloadRemovalBatch", "CachePayloadRemovalBatchEntry", "CachePayloadRemovalBatchResponseTime", "CacheReferenceDate", "CacheSanction", "CacheSetHash", "CacheTtlCounter", "CacheTtlCounterEntry", "CacheTtlCounterEntryRemovalBatch", "CacheTtlCounterEntryRemovalBatchEntry", "CacheTtlCounterEntryRemovalBatchResponseTime", "HashCacheAssemblyInstance", "HashCacheAssemblyInstanceEntry", "HashCacheAssemblyInstanceJournal", "LocalCacheInstance", "LocalCacheInstanceKey", "LocalCacheInstanceLru". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
