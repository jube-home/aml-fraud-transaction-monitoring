---
layout: default
title: ArchiveEntityAnalysisModelAbstractionEntry
parent: Archive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ArchiveEntityAnalysisModelAbstractionEntry

Abstraction rule matches recorded against one distinct search key value during the background search key calculation, which is what lets an abstraction be counted without replaying the archive.

The ArchiveEntityAnalysisModelAbstractionEntry table is in the Archive area of the database schema and has 7 columns.

Dynamic SQL may read the ArchiveEntityAnalysisModelAbstractionEntry table.

## ArchiveEntityAnalysisModelAbstractionEntry columns

```sql
CREATE TABLE "ArchiveEntityAnalysisModelAbstractionEntry" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "SearchKey" text,
    -- Whether this field is a search key, meaning values are indexed and cached for lookup by that key. Nullable smallint, not a boolean: 1 is a search key, 0 or NULL is not.
    "SearchValue" text,
    "Value" double precision,
    "EntityAnalysisModelSearchKeyDistinctValueCalculationInstanceId" integer,
    "EntityAnalysisModelAbstractionRuleId" integer,
    "CreatedDate" timestamp without time zone,
    CONSTRAINT "PK_ArchiveEntityAnalysisModelAbstractionEntry" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Truncated_EAMSKCE_EAMSKDVCI" FOREIGN KEY ("EntityAnalysisModelSearchKeyDistinctValueCalculationInstanceId") REFERENCES "EntityAnalysisModelSearchKeyDistinctValueCalculationInstance" ("Id")
);
COMMENT ON TABLE "ArchiveEntityAnalysisModelAbstractionEntry" IS 'Abstraction rule matches recorded against one distinct search key value during the background search key calculation, which is what lets an abstraction be counted without replaying the archive.';
```

## ArchiveEntityAnalysisModelAbstractionEntry indexes

```sql
CREATE INDEX "IX_ArchiveEntityAnalysisModelAbstractionEntry_CreatedDate_Searc" ON "ArchiveEntityAnalysisModelAbstractionEntry" USING btree ("CreatedDate" DESC, "SearchKey", "Value");
```

## ArchiveEntityAnalysisModelAbstractionEntry relationships

The ArchiveEntityAnalysisModelAbstractionEntry table joins to these tables:

```text
"ArchiveEntityAnalysisModelAbstractionEntry"."EntityAnalysisModelAbstractionRuleId" = "EntityAnalysisModelAbstractionRule"."Id" (by name, many to zero or one)
"ArchiveEntityAnalysisModelAbstractionEntry"."EntityAnalysisModelSearchKeyDistinctValueCalculationInstanceId" = "EntityAnalysisModelSearchKeyDistinctValueCalculationInstance"."Id" (declared, many to zero or one)
```

The diagram of the ArchiveEntityAnalysisModelAbstractionEntry table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ArchiveEntityAnalysisModelAbstractionEntry {
        int Id PK
        int EntityAnalysisModelSearchKeyDistinctValueCalculationInstance FK
        int EntityAnalysisModelAbstractionRuleId
    }
    EntityAnalysisModelAbstractionRule {
        int Id PK
    }
    EntityAnalysisModelSearchKeyDistinctValueCalculationInstance {
        int Id PK
    }
    ArchiveEntityAnalysisModelAbstractionEntry }o..o| EntityAnalysisModelAbstractionRule : "EntityAnalysisModelAbstractionRuleId = Id, by name"
    ArchiveEntityAnalysisModelAbstractionEntry }o--o| EntityAnalysisModelSearchKeyDistinctValueCalculationInstance : "EntityAnalysisModelSearchKeyDistinctValueCalculationInstanceId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ArchiveEntityAnalysisModelAbstractionEntry code

The ArchiveEntityAnalysisModelAbstractionEntry table is mapped by the class `Jube.Data.Poco.ArchiveEntityAnalysisModelAbstractionEntry` in `Jube.Data/Poco/ArchiveEntityAnalysisModelAbstractionEntry.cs`.
