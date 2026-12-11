---
layout: default
title: ArchiveKeyReindex
parent: Archive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ArchiveKeyReindex

One row per field flagged Archive Key, recording whether the keys of that field have been written for the whole of its history in ArchiveKey and the counts of the last walk of Archive that wrote them. Flagging a field only writes its keys for transactions processed from then on, so a walk of Archive reads the archived JSON of every earlier transaction and upserts the key. The row is the status of the field and the record of the walk in one.

The ArchiveKeyReindex table is in the Archive area of the database schema and has 35 columns.

Dynamic SQL may not read the ArchiveKeyReindex table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ArchiveKeyReindex columns

ArchiveKeyReindex: columns 1 to 18 of 35.

```sql
CREATE TABLE "ArchiveKeyReindex" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server-assigned identity of the record.
    "Guid" uuid NOT NULL,
    -- The public identity of the record.
    "TenantRegistryId" integer NOT NULL,
    -- The tenant that owns the model the field belongs to.
    "EntityAnalysisModelId" integer NOT NULL,
    -- The model the field belongs to. Field names repeat across models, so every walk is scoped to the model through Archive.
    "SourceKindId" smallint NOT NULL,
    -- Enumeration (ArchiveKeySourceKind): 6 Request XPath, 7 Inline script property, 8 Inline function, 11 Abstraction rule, 12 Abstraction calculation, 13 TTL counter, 14 HTTP adaptation, 16 Activation rule.
    "SourceGuid" uuid NOT NULL,
    -- The Guid of the field the keys are for: the entity Guid, or for an inline script property the Guid derived from the inline script registration and the property name.
    "Key" text NOT NULL,
    -- The ArchiveKey key: the field name, with spaces replaced by underscores exactly as the engine writes it.
    "ProcessingTypeId" smallint NOT NULL,
    -- Enumeration (ArchiveKeyProcessingType), the ArchiveKey.ProcessingTypeId the keys are written under: 1 Payload, 3 Inline function, 5 Abstraction rule, 6 Abstraction calculation, 9 HTTP adaptation, 11 Activation rule, 13 TTL counter.
    "ValueColumnId" smallint NOT NULL,
    -- The typed ArchiveKey column the value is written to: 1 KeyValueString, 2 KeyValueInteger, 3 KeyValueFloat, 4 KeyValueBoolean, 5 KeyValueDate, 6 KeyValueLong.
    "DataTypeId" smallint NOT NULL,
    -- The data type of the field: 1 String, 2 Integer, 3 Float, 4 Date, 5 Boolean, 6 Latitude, 7 Longitude, 8 IP.
    "ExtractionId" smallint NOT NULL,
    -- Enumeration (ArchiveKeyExtraction): 1 Value, the key carries the archived value; 2 Presence, the key is written as true when the path exists in the archived JSON, as for an activation rule.
    "JsonPath" text[] NOT NULL,
    -- The path of the value in Archive.Json as the segments of a Postgres text array, for example payload then the field name.
    "StatusId" smallint NOT NULL,
    -- Enumeration (ArchiveKeyReindexStatus): 1 Awaiting synchronisation, 2 Pending, 3 Running, 4 Indexed, 5 Failed, 6 Retired.
    "RequestKindId" smallint NOT NULL,
    -- Enumeration (ArchiveKeyReindexRequestKind): 1 Flag approved, 2 Manual, 3 Definition changed, 4 Upgrade, the walk made by the migration that introduced Archive Key history.
    "RequestedDate" timestamp without time zone NOT NULL,
    -- UTC. When the walk was requested.
    "RequestedUser" character varying(450) NOT NULL,
    -- Who or what requested the walk.
    "EligibleDate" timestamp without time zone,
    -- UTC. The earliest time the walk may start, so that transactions still in the archiver buffer when the field was approved are written first. Null when it may start at once.
    "StartedDate" timestamp without time zone
    -- UTC. When the last walk started.
);
COMMENT ON TABLE "ArchiveKeyReindex" IS 'One row per field flagged Archive Key, recording whether the keys of that field have been written for the whole of its history in ArchiveKey and the counts of the last walk of Archive that wrote them. Flagging a field only writes its keys for transactions processed from then on, so a walk of Archive reads the archived JSON of every earlier transaction and upserts the key. The row is the status of the field and the record of the walk in one.';
```

ArchiveKeyReindex: columns 19 to 35 of 35.

```sql
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "CompletedDate" timestamp without time zone;
-- UTC. When the last walk finished. Null until it has.
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "HeartbeatDate" timestamp without time zone;
-- UTC. The last time the walk committed a batch; a running row whose heartbeat is old was abandoned.
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "ClaimedBy" character varying(450);
-- The node or process running the walk.
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "RunCount" integer DEFAULT (0) NOT NULL;
-- How many walks have been started for the field.
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "ErrorCode" character varying(50);
-- The SQLSTATE of the failure that stopped the last walk, never database text. Null otherwise.
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "HighWaterMarkId" bigint DEFAULT (0) NOT NULL;
-- The newest Archive identity the walk covers. Later transactions are keyed by the engine as they are archived.
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "LastArchiveId" bigint DEFAULT (0) NOT NULL;
-- The Archive identity the last committed batch finished at; an interrupted walk resumes from here.
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "Scanned" bigint DEFAULT (0) NOT NULL;
-- How many Archive rows of the model the last walk read.
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "WithValue" bigint DEFAULT (0) NOT NULL;
-- How many of those carried a value at the path.
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "Inserted" bigint DEFAULT (0) NOT NULL;
-- How many ArchiveKey rows the last walk inserted.
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "Updated" bigint DEFAULT (0) NOT NULL;
-- How many existing ArchiveKey rows the last walk corrected because their value differed from the archived JSON. The earlier value is kept in ArchiveKeyVersion.
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "CastFailed" bigint DEFAULT (0) NOT NULL;
-- How many values could not be cast to the type of the field and so were counted and not keyed, as the engine would also have skipped them. WithValue less CastFailed is the number of live keys.
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "SampleCompared" integer DEFAULT (0) NOT NULL;
-- How many randomly sampled Archive rows had their archived value compared with the ArchiveKey row after the walk.
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "SampleMismatched" integer DEFAULT (0) NOT NULL;
-- How many of the sampled rows disagreed. A mismatch is reported, not hidden.
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "Deleted" smallint DEFAULT (0) NOT NULL;
-- 1 when the record has been logically deleted, otherwise 0.
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "DeletedDate" timestamp without time zone;
-- UTC. When the record was logically deleted.
ALTER TABLE "ArchiveKeyReindex" ADD COLUMN "DeletedUser" character varying(450);
-- The user who logically deleted the record.
```

ArchiveKeyReindex: constraints.

```sql
ALTER TABLE "ArchiveKeyReindex" ADD CONSTRAINT "PK_ArchiveKeyReindex" PRIMARY KEY ("Id");
```

## ArchiveKeyReindex indexes

```sql
CREATE UNIQUE INDEX "IX_ArchiveKeyReindex_Guid" ON "ArchiveKeyReindex" USING btree ("Guid");
CREATE UNIQUE INDEX "IX_ArchiveKeyReindex_Model_Kind_Source" ON "ArchiveKeyReindex" USING btree ("EntityAnalysisModelId", "SourceKindId", "SourceGuid") WHERE "Deleted" = 0;
CREATE INDEX "IX_ArchiveKeyReindex_StatusId" ON "ArchiveKeyReindex" USING btree ("StatusId") WHERE "Deleted" = 0;
CREATE INDEX "IX_ArchiveKeyReindex_TenantRegistryId" ON "ArchiveKeyReindex" USING btree ("TenantRegistryId");
```

## ArchiveKeyReindex relationships

The ArchiveKeyReindex table joins to these tables:

```text
"ArchiveKeyReindex"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "ArchiveKeyReindex" not readable by dynamic SQL)
"ArchiveKeyReindex"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ArchiveKeyReindex" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the ArchiveKeyReindex table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ArchiveKeyReindex["ArchiveKeyReindex (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
        int EntityAnalysisModelId
    }
    EntityAnalysisModel {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ArchiveKeyReindex }o..|| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
    ArchiveKeyReindex }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ArchiveKeyReindex", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ArchiveKeyReindex code

The ArchiveKeyReindex table is mapped by the class `Jube.Data.Poco.ArchiveKeyReindex` in `Jube.Data/Poco/ArchiveKeyReindex.cs`.
