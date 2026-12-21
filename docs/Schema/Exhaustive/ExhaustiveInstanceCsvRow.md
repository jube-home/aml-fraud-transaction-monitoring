---
layout: default
title: ExhaustiveInstanceCsvRow
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveInstanceCsvRow

The ExhaustiveInstanceCsvRow table has no description on its mapped class.

The ExhaustiveInstanceCsvRow table is in the Exhaustive area of the database schema and has 4 columns.

Dynamic SQL may not read the ExhaustiveInstanceCsvRow table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ExhaustiveInstanceCsvRow columns

```sql
CREATE TABLE "ExhaustiveInstanceCsvRow" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveInstanceCsvId" integer NOT NULL,
    "EntityAnalysisModelInstanceEntryGuid" uuid NOT NULL,
    "Json" jsonb,
    CONSTRAINT "PK_ExhaustiveInstanceCsvRow" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EICsvRow_Store" FOREIGN KEY ("ExhaustiveInstanceCsvId") REFERENCES "ExhaustiveInstanceCsv" ("Id")
);
```

## ExhaustiveInstanceCsvRow indexes

```sql
CREATE INDEX "IX_EICsvRow_StoreId_Guid" ON "ExhaustiveInstanceCsvRow" USING btree ("ExhaustiveInstanceCsvId", "EntityAnalysisModelInstanceEntryGuid");
```

## ExhaustiveInstanceCsvRow relationships

The ExhaustiveInstanceCsvRow table joins to these tables:

```text
"ExhaustiveInstanceCsvRow"."ExhaustiveInstanceCsvId" = "ExhaustiveInstanceCsv"."Id" (declared, many to one, "ExhaustiveInstanceCsvRow" not readable by dynamic SQL, "ExhaustiveInstanceCsv" not readable by dynamic SQL)
```

The diagram of the ExhaustiveInstanceCsvRow table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveInstanceCsv["ExhaustiveInstanceCsv (not readable by dynamic SQL)"] {
        int Id PK
    }
    ExhaustiveInstanceCsvRow["ExhaustiveInstanceCsvRow (not readable by dynamic SQL)"] {
        bigint Id PK
        int ExhaustiveInstanceCsvId FK
    }
    ExhaustiveInstanceCsvRow }o--|| ExhaustiveInstanceCsv : "ExhaustiveInstanceCsvId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ExhaustiveInstanceCsv", "ExhaustiveInstanceCsvRow". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ExhaustiveInstanceCsvRow code

The ExhaustiveInstanceCsvRow table is mapped by the class `Jube.Data.Poco.ExhaustiveInstanceCsvRow` in `Jube.Data/Poco/ExhaustiveInstanceCsvRow.cs`.
