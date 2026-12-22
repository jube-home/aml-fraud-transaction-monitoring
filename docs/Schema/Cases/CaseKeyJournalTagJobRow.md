---
layout: default
title: CaseKeyJournalTagJobRow
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseKeyJournalTagJobRow

The Tags a transaction had before a job changed it, kept so that the job can be undone. One row for each transaction the job changed.

The CaseKeyJournalTagJobRow table is in the Cases area of the database schema and has 4 columns.

Dynamic SQL may not read the CaseKeyJournalTagJobRow table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseKeyJournalTagJobRow columns

```sql
CREATE TABLE "CaseKeyJournalTagJobRow" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server-assigned identity of the record.
    "CaseKeyJournalTagJobId" bigint NOT NULL,
    -- The job that changed the transaction; the rows are removed with the job.
    "EntityAnalysisModelInstanceEntryGuid" uuid NOT NULL,
    -- The archived transaction that was changed.
    "PreviousTagJson" text NOT NULL,
    -- The Tag names it carried before, as a JSON array.
    CONSTRAINT "PK_CaseKeyJournalTagJobRow" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseKeyJournalTagJobRow_CaseKeyJournalTagJobId_CaseKeyJourna" FOREIGN KEY ("CaseKeyJournalTagJobId") REFERENCES "CaseKeyJournalTagJob" ("Id") ON DELETE CASCADE
);
COMMENT ON TABLE "CaseKeyJournalTagJobRow" IS 'The Tags a transaction had before a job changed it, kept so that the job can be undone. One row for each transaction the job changed.';
```

## CaseKeyJournalTagJobRow indexes

```sql
CREATE INDEX "IX_CaseKeyJournalTagJobRow_Job" ON "CaseKeyJournalTagJobRow" USING btree ("CaseKeyJournalTagJobId", "Id");
```

## CaseKeyJournalTagJobRow relationships

The CaseKeyJournalTagJobRow table joins to these tables:

```text
"CaseKeyJournalTagJobRow"."CaseKeyJournalTagJobId" = "CaseKeyJournalTagJob"."Id" (declared, many to one, "CaseKeyJournalTagJobRow" not readable by dynamic SQL, "CaseKeyJournalTagJob" not readable by dynamic SQL)
```

The diagram of the CaseKeyJournalTagJobRow table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseKeyJournalTagJob["CaseKeyJournalTagJob (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CaseKeyJournalTagJobRow["CaseKeyJournalTagJobRow (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint CaseKeyJournalTagJobId FK
    }
    CaseKeyJournalTagJobRow }o--|| CaseKeyJournalTagJob : "CaseKeyJournalTagJobId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseKeyJournalTagJob", "CaseKeyJournalTagJobRow". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseKeyJournalTagJobRow code

The CaseKeyJournalTagJobRow table is mapped by the class `Jube.Data.Poco.CaseKeyJournalTagJobRow` in `Jube.Data/Poco/CaseKeyJournalTagJobRow.cs`.
