---
layout: default
title: Archive
parent: Archive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# Archive

The permanent record of model invocations: one row per transaction processed, holding the whole request and response payload as JSON along with the entry key value, the elevation reached, the activation count and the reference date. This is the table that grows fastest in the system and the one most analysis is built on, so never read it without a date range or a key. ArchiveKey holds the same entry broken out into searchable columns.

The Archive table is in the Archive area of the database schema and has 15 columns.

Dynamic SQL may read the Archive table.

## Archive columns

```sql
CREATE TABLE "Archive" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Json" jsonb,
    "EntityAnalysisModelInstanceEntryGuid" uuid,
    "EntryKeyValue" text,
    "ResponseElevation" double precision,
    "EntityAnalysisModelActivationRuleId" integer,
    "EntityAnalysisModelId" integer,
    "ActivationRuleCount" integer,
    "CreatedDate" timestamp without time zone,
    -- When the platform first processed the transaction, in UTC. Reprocessing does not change it; see LastRewrittenDate for when a record was last rewritten.
    "ReferenceDate" timestamp without time zone,
    "Version" integer,
    "EntityAnalysisModelsReprocessingRuleInstanceId" integer,
    "LastRewrittenDate" timestamp without time zone,
    -- When reprocessing last rewrote this record, in UTC. Null for a record that reprocessing has never rewritten, and for a record a replay found already equal to its replay and so left alone. CreatedDate is never moved by a replay and keeps the time the platform first processed the transaction; this column is the only mark of a rewrite, alongside Version and EntityAnalysisModelsReprocessingRuleInstanceId.
    "ResponseElevationOutcomeId" smallint DEFAULT (0) NOT NULL,
    -- Enumeration (ResponseElevationOutcome): 0 None, 1 Hold, 2 Decline. What the response elevation range of the transaction did at the time it was processed, stamped once from the same resolution that raises the payment hold: 1 when the range holds, so the payment waited for a person to release or refuse it, 2 when the range declines, and 0 when the elevation fell in no range, in a range that neither holds nor declines, or when an Inline Script vetoed the hold. The outcomes are exclusive, a transaction being exactly one of them, and a range that carries both flags resolves to 2, Decline. It never changes when the hold is later released or refused, nor when reprocessing rewrites the record. The payload carries the same id as responseElevationOutcomeId.
    "BatchedDate" timestamp without time zone,
    -- When the row was written by a bulk insert, UTC; CreatedDate is when the transaction was queued
    CONSTRAINT "PK_Archive" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Archive_EntityAnalysisModelId_EntityAnalysisModel_Id" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id")
);
COMMENT ON TABLE "Archive" IS 'The permanent record of model invocations: one row per transaction processed, holding the whole request and response payload as JSON along with the entry key value, the elevation reached, the activation count and the reference date. This is the table that grows fastest in the system and the one most analysis is built on, so never read it without a date range or a key. ArchiveKey holds the same entry broken out into searchable columns.';
```

## Archive indexes

```sql
CREATE INDEX "IX_Archive_CreatedDate" ON "Archive" USING btree ("CreatedDate" DESC);
CREATE INDEX "IX_Archive_EntityAnalysisModelId_EntityAnalysisModelActivationR" ON "Archive" USING btree ("EntityAnalysisModelId", "EntityAnalysisModelActivationRuleId", "ActivationRuleCount");
CREATE INDEX "IX_Archive_EntityAnalysisModelId_EntryKeyValue" ON "Archive" USING btree ("EntityAnalysisModelId", "EntryKeyValue");
CREATE INDEX "IX_Archive_EntityAnalysisModelId_ReferenceDate" ON "Archive" USING btree ("EntityAnalysisModelId", "ReferenceDate" DESC);
CREATE UNIQUE INDEX "IX_Archive_EntityAnalysisModelInstanceEntryGuid" ON "Archive" USING btree ("EntityAnalysisModelInstanceEntryGuid");
CREATE INDEX "IX_Archive_EntryKeyValue_EntityAnalysisModelId" ON "Archive" USING btree ("EntryKeyValue", "EntityAnalysisModelId" DESC);
CREATE INDEX "IX_Archive_Json" ON "Archive" USING gin ("Json");
CREATE INDEX "IX_Archive_Model_ReferenceDate_Hold" ON "Archive" USING btree ("EntityAnalysisModelId", "ReferenceDate", "Id") WHERE "Json" ? 'hold';
COMMENT ON INDEX "IX_Archive_Model_ReferenceDate_Hold" IS 'Holds only: serves the held payments list of a model, oldest transaction first, without reading the transactions that were never held.';
CREATE INDEX "IX_Archive_ReferenceDate" ON "Archive" USING btree ("ReferenceDate" DESC);
```

## Archive relationships

The Archive table joins to these tables:

```text
"Archive"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"Archive"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (by name, many to zero or one)
```

These tables join to the Archive table:

```text
"ArchiveKey"."EntityAnalysisModelInstanceEntryGuid" = "Archive"."EntityAnalysisModelInstanceEntryGuid" (declared, many to one)
"ArchiveVersion"."ArchiveId" = "Archive"."Id" (declared, many to zero or one)
"CaseSuppressionTransaction"."ArchiveId" = "Archive"."Id" (by name, many to one)
"GraphEdgeEvent"."ArchiveId" = "Archive"."Id" (by name, many to one, "GraphEdgeEvent" not readable by dynamic SQL)
```

The diagram of the Archive table shows it with 6 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Archive {
        bigint Id PK
        uuid EntityAnalysisModelInstanceEntryGuid UK
        int EntityAnalysisModelActivationRuleId
        int EntityAnalysisModelId FK
    }
    ArchiveKey {
        uuid EntityAnalysisModelInstanceEntryGuid FK
    }
    ArchiveVersion {
        bigint ArchiveId FK
    }
    CaseSuppressionTransaction {
        bigint ArchiveId
    }
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelActivationRule {
        int Id PK
    }
    GraphEdgeEvent["GraphEdgeEvent (not readable by dynamic SQL)"] {
        bigint ArchiveId
    }
    Archive }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    Archive }o..o| EntityAnalysisModelActivationRule : "EntityAnalysisModelActivationRuleId = Id, by name"
    ArchiveKey }o--|| Archive : "EntityAnalysisModelInstanceEntryGuid = EntityAnalysisModelInstanceEntryGuid, declared"
    ArchiveVersion }o--o| Archive : "ArchiveId = Id, declared"
    CaseSuppressionTransaction }o..|| Archive : "ArchiveId = Id, by name"
    GraphEdgeEvent }o..|| Archive : "ArchiveId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "GraphEdgeEvent". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## Archive code

The Archive table is mapped by the class `Jube.Data.Poco.Archive` in `Jube.Data/Poco/Archive.cs`.
