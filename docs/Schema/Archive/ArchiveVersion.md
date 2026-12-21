---
layout: default
title: ArchiveVersion
parent: Archive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ArchiveVersion

Superseded Archive rows, kept when an archived entry is rewritten, for instance by reprocessing. The live entry is in Archive.

The ArchiveVersion table is in the Archive area of the database schema and has 16 columns.

Dynamic SQL may read the ArchiveVersion table.

## ArchiveVersion columns

```sql
CREATE TABLE "ArchiveVersion" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ArchiveId" bigint,
    "Json" jsonb,
    "EntityAnalysisModelInstanceEntryGuid" uuid,
    "EntryKeyValue" text,
    "ResponseElevation" double precision,
    "EntityAnalysisModelActivationRuleId" integer,
    "EntityAnalysisModelId" integer,
    "ActivationRuleCount" integer,
    "CreatedDate" timestamp without time zone,
    "ReferenceDate" timestamp without time zone,
    "Version" integer,
    "EntityAnalysisModelsReprocessingRuleInstanceId" integer,
    "LastRewrittenDate" timestamp without time zone,
    -- When reprocessing last rewrote the superseded record before it was superseded, in UTC, copied from Archive.LastRewrittenDate at the moment the record was versioned. Null when the superseded record had never been rewritten.
    "ResponseElevationOutcomeId" smallint DEFAULT (0) NOT NULL,
    -- Enumeration (ResponseElevationOutcome): 0 None, 1 Hold, 2 Decline, copied from Archive.ResponseElevationOutcomeId at the moment the record was versioned. The outcomes are exclusive, a transaction being exactly one of them.
    "BatchedDate" timestamp without time zone,
    -- When the superseded record was written by a bulk insert, in UTC, copied from Archive.BatchedDate at the moment the record was versioned. Null for a record written before the column existed.
    CONSTRAINT "PK_ArchiveVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ArchiveVersion_ArchiveId_Archive_Id" FOREIGN KEY ("ArchiveId") REFERENCES "Archive" ("Id"),
    CONSTRAINT "FK_ArchiveVersion_EntityAnalysisModelId_EntityAnalysisModel_Id" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id")
);
COMMENT ON TABLE "ArchiveVersion" IS 'Superseded Archive rows, kept when an archived entry is rewritten, for instance by reprocessing. The live entry is in Archive.';
```

## ArchiveVersion indexes

```sql
CREATE INDEX "IX_ArchiveVersion_ArchiveId" ON "ArchiveVersion" USING btree ("ArchiveId");
CREATE INDEX "IX_ArchiveVersion_EntityAnalysisModelId" ON "ArchiveVersion" USING btree ("EntityAnalysisModelId");
```

## ArchiveVersion relationships

The ArchiveVersion table joins to these tables:

```text
"ArchiveVersion"."ArchiveId" = "Archive"."Id" (declared, many to zero or one)
"ArchiveVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"ArchiveVersion"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (by name, many to zero or one)
```

The diagram of the ArchiveVersion table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Archive {
        bigint Id PK
    }
    ArchiveVersion {
        bigint Id PK
        bigint ArchiveId FK
        int EntityAnalysisModelActivationRuleId
        int EntityAnalysisModelId FK
    }
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelActivationRule {
        int Id PK
    }
    ArchiveVersion }o--o| Archive : "ArchiveId = Id, declared"
    ArchiveVersion }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    ArchiveVersion }o..o| EntityAnalysisModelActivationRule : "EntityAnalysisModelActivationRuleId = Id, by name"
```

Every entity in the diagram is named exactly as its table.

## ArchiveVersion code

The ArchiveVersion table is mapped by the class `Jube.Data.Poco.ArchiveVersion` in `Jube.Data/Poco/ArchiveVersion.cs`.
