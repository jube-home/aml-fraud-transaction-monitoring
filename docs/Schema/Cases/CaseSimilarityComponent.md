---
layout: default
title: CaseSimilarityComponent
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseSimilarityComponent

One fact about a case used to find similar cases in the same case workflow. The set of rows for a case is its similarity vector. Rebuilt by the similarity sweep while the case is open and left as it stood once the case is closed. Informational only: nothing here affects ranking.

The CaseSimilarityComponent table is in the Cases area of the database schema and has 8 columns.

Dynamic SQL may not read the CaseSimilarityComponent table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseSimilarityComponent columns

```sql
CREATE TABLE "CaseSimilarityComponent" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseId" integer NOT NULL,
    -- The case the fact describes.
    "CaseWorkflowGuid" uuid NOT NULL,
    -- The case workflow the case belongs to. Cases are only compared within one workflow.
    "KindId" smallint NOT NULL,
    -- Enumeration (CaseSimilarityKind), the kind of fact: 1 Rule, 2 Model, 3 Tag, 4 Entity, 5 Category, 6 Measure, 7 Feature, 8 Band.
    "Component" character varying(300) NOT NULL,
    -- The fact itself. Rule, model and tag names are stored as they are. Entity and Category facts are the field name and a keyed hash of the value, never the value. Measure, Feature and Band facts are a name and a size band.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user or process that swept it.
    CONSTRAINT "PK_CaseSimilarityComponent" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseSimilarityComponent" IS 'One fact about a case used to find similar cases in the same case workflow. The set of rows for a case is its similarity vector. Rebuilt by the similarity sweep while the case is open and left as it stood once the case is closed. Informational only: nothing here affects ranking.';
```

## CaseSimilarityComponent indexes

```sql
CREATE UNIQUE INDEX "IX_CaseSimilarityComponent_Case" ON "CaseSimilarityComponent" USING btree ("CaseId", "KindId", "Component");
CREATE INDEX "IX_CaseSimilarityComponent_Lookup" ON "CaseSimilarityComponent" USING btree ("CaseWorkflowGuid", "KindId", "Component") INCLUDE ("CaseId") WHERE "Deleted" = 0;
```

## CaseSimilarityComponent relationships

The CaseSimilarityComponent table joins to these tables:

```text
"CaseSimilarityComponent"."CaseId" = "Case"."Id" (by name, many to one, "CaseSimilarityComponent" not readable by dynamic SQL)
```

The diagram of the CaseSimilarityComponent table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseSimilarityComponent["CaseSimilarityComponent (not readable by dynamic SQL)"] {
        bigint Id PK
        int CaseId
    }
    CaseSimilarityComponent }o..|| Case : "CaseId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseSimilarityComponent". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseSimilarityComponent code

The CaseSimilarityComponent table is mapped by the class `Jube.Data.Poco.CaseSimilarityComponent` in `Jube.Data/Poco/CaseSimilarityComponent.cs`.
