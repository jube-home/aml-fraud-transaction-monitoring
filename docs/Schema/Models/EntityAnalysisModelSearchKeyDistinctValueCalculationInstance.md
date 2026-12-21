---
layout: default
title: EntityAnalysisModelSearchKeyDistinctValueCalculationInstance
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelSearchKeyDistinctValueCalculationInstance

One distinct value of a search key within a calculation pass, with its entry count and when its abstraction matches were last refreshed.

The EntityAnalysisModelSearchKeyDistinctValueCalculationInstance table is in the Models area of the database schema and has 8 columns.

Dynamic SQL may read the EntityAnalysisModelSearchKeyDistinctValueCalculationInstance table.

## EntityAnalysisModelSearchKeyDistinctValueCalculationInstance columns

```sql
CREATE TABLE "EntityAnalysisModelSearchKeyDistinctValueCalculationInstance" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelSearchKeyCalculationInstanceId" integer,
    "SearchKeyValue" text,
    "CreatedDate" timestamp without time zone,
    "EntryCount" integer,
    "EntryCountUpdatedDate" timestamp without time zone,
    "AbstractionRulesMatchesUpdatedDate" timestamp without time zone,
    "CompletedDate" timestamp without time zone,
    CONSTRAINT "PK_EntityAnalysisModelSearchKeyDistinctValueCalculationInstance" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Truncated_EAMSKDVCI_EAMSKCI" FOREIGN KEY ("EntityAnalysisModelSearchKeyCalculationInstanceId") REFERENCES "EntityAnalysisModelSearchKeyCalculationInstance" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelSearchKeyDistinctValueCalculationInstance" IS 'One distinct value of a search key within a calculation pass, with its entry count and when its abstraction matches were last refreshed.';
```

## EntityAnalysisModelSearchKeyDistinctValueCalculationInstance indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelSearchKeyDistinctValueCalculationInstance" ON "EntityAnalysisModelSearchKeyDistinctValueCalculationInstance" USING btree ("EntityAnalysisModelSearchKeyCalculationInstanceId");
```

## EntityAnalysisModelSearchKeyDistinctValueCalculationInstance relationships

The EntityAnalysisModelSearchKeyDistinctValueCalculationInstance table joins to these tables:

```text
"EntityAnalysisModelSearchKeyDistinctValueCalculationInstance"."EntityAnalysisModelSearchKeyCalculationInstanceId" = "EntityAnalysisModelSearchKeyCalculationInstance"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelSearchKeyDistinctValueCalculationInstance table:

```text
"ArchiveEntityAnalysisModelAbstractionEntry"."EntityAnalysisModelSearchKeyDistinctValueCalculationInstanceId" = "EntityAnalysisModelSearchKeyDistinctValueCalculationInstance"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelSearchKeyDistinctValueCalculationInstance table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ArchiveEntityAnalysisModelAbstractionEntry {
        int EntityAnalysisModelSearchKeyDistinctValueCalculationInstance FK
    }
    EntityAnalysisModelSearchKeyCalculationInstance {
        int Id PK
    }
    EntityAnalysisModelSearchKeyDistinctValueCalculationInstance {
        int Id PK
        int EntityAnalysisModelSearchKeyCalculationInstanceId FK
    }
    ArchiveEntityAnalysisModelAbstractionEntry }o--o| EntityAnalysisModelSearchKeyDistinctValueCalculationInstance : "EntityAnalysisModelSearchKeyDistinctValueCalculationInstanceId = Id, declared"
    EntityAnalysisModelSearchKeyDistinctValueCalculationInstance }o--o| EntityAnalysisModelSearchKeyCalculationInstance : "EntityAnalysisModelSearchKeyCalculationInstanceId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelSearchKeyDistinctValueCalculationInstance code

The EntityAnalysisModelSearchKeyDistinctValueCalculationInstance table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelSearchKeyDistinctValueCalculationInstance` in `Jube.Data/Poco/EntityAnalysisModelSearchKeyDistinctValueCalculationInstance.cs`.
