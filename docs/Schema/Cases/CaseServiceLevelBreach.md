---
layout: default
title: CaseServiceLevelBreach
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseServiceLevelBreach

One row per case and service level dimension that has been found in breach, so the breach is recorded and notified once however many sweeps see it.

The CaseServiceLevelBreach table is in the Cases area of the database schema and has 4 columns.

Dynamic SQL may not read the CaseServiceLevelBreach table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseServiceLevelBreach columns

```sql
CREATE TABLE "CaseServiceLevelBreach" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseId" integer NOT NULL,
    -- The case that breached, matching Case.Id.
    "DimensionId" smallint NOT NULL,
    -- Enumeration (ServiceLevelDimension): 1 First view, 2 Ownership, 3 Resolution, 4 Status dwell.
    "BreachedDate" timestamp without time zone NOT NULL,
    -- When the sweep first found the breach (UTC).
    CONSTRAINT "PK_CaseServiceLevelBreach" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseServiceLevelBreach" IS 'One row per case and service level dimension that has been found in breach, so the breach is recorded and notified once however many sweeps see it.';
```

## CaseServiceLevelBreach indexes

```sql
CREATE INDEX "IX_CaseServiceLevelBreach_BreachedDate" ON "CaseServiceLevelBreach" USING btree ("BreachedDate");
CREATE UNIQUE INDEX "IX_CaseServiceLevelBreach_CaseDimension" ON "CaseServiceLevelBreach" USING btree ("CaseId", "DimensionId");
```

## CaseServiceLevelBreach relationships

The CaseServiceLevelBreach table joins to these tables:

```text
"CaseServiceLevelBreach"."CaseId" = "Case"."Id" (by name, many to one, "CaseServiceLevelBreach" not readable by dynamic SQL)
```

The diagram of the CaseServiceLevelBreach table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseServiceLevelBreach["CaseServiceLevelBreach (not readable by dynamic SQL)"] {
        bigint Id PK
        int CaseId
    }
    CaseServiceLevelBreach }o..|| Case : "CaseId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseServiceLevelBreach". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseServiceLevelBreach code

The CaseServiceLevelBreach table is mapped by the class `Jube.Data.Poco.CaseServiceLevelBreach` in `Jube.Data/Poco/CaseServiceLevelBreach.cs`.
