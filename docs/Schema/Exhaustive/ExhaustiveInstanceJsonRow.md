---
layout: default
title: ExhaustiveInstanceJsonRow
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveInstanceJsonRow

The ExhaustiveInstanceJsonRow table has no description on its mapped class.

The ExhaustiveInstanceJsonRow table is in the Exhaustive area of the database schema and has 4 columns.

Dynamic SQL may not read the ExhaustiveInstanceJsonRow table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ExhaustiveInstanceJsonRow columns

```sql
CREATE TABLE "ExhaustiveInstanceJsonRow" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveInstanceJsonId" integer NOT NULL,
    "EntityAnalysisModelInstanceEntryGuid" uuid NOT NULL,
    "Json" jsonb,
    CONSTRAINT "PK_ExhaustiveInstanceJsonRow" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EIJsonRow_Store" FOREIGN KEY ("ExhaustiveInstanceJsonId") REFERENCES "ExhaustiveInstanceJson" ("Id")
);
```

## ExhaustiveInstanceJsonRow indexes

```sql
CREATE INDEX "IX_EIJsonRow_StoreId_Guid" ON "ExhaustiveInstanceJsonRow" USING btree ("ExhaustiveInstanceJsonId", "EntityAnalysisModelInstanceEntryGuid");
```

## ExhaustiveInstanceJsonRow relationships

The ExhaustiveInstanceJsonRow table joins to these tables:

```text
"ExhaustiveInstanceJsonRow"."ExhaustiveInstanceJsonId" = "ExhaustiveInstanceJson"."Id" (declared, many to one, "ExhaustiveInstanceJsonRow" not readable by dynamic SQL, "ExhaustiveInstanceJson" not readable by dynamic SQL)
```

The diagram of the ExhaustiveInstanceJsonRow table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveInstanceJson["ExhaustiveInstanceJson (not readable by dynamic SQL)"] {
        int Id PK
    }
    ExhaustiveInstanceJsonRow["ExhaustiveInstanceJsonRow (not readable by dynamic SQL)"] {
        bigint Id PK
        int ExhaustiveInstanceJsonId FK
    }
    ExhaustiveInstanceJsonRow }o--|| ExhaustiveInstanceJson : "ExhaustiveInstanceJsonId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ExhaustiveInstanceJson", "ExhaustiveInstanceJsonRow". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ExhaustiveInstanceJsonRow code

The ExhaustiveInstanceJsonRow table is mapped by the class `Jube.Data.Poco.ExhaustiveInstanceJsonRow` in `Jube.Data/Poco/ExhaustiveInstanceJsonRow.cs`.
