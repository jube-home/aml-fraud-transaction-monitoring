---
layout: default
title: CaseKeyJournalPin
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseKeyJournalPin

Transactions an analyst has pinned in the Case Key Journal of a Case. A pinned transaction stays at the top of the journal in every lens and window and travels with the case as a fact, so everyone working the case sees the same ones. One row per case and transaction; unpinning sets Pinned to 0 rather than removing the row.

The CaseKeyJournalPin table is in the Cases area of the database schema and has 8 columns.

Dynamic SQL may not read the CaseKeyJournalPin table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseKeyJournalPin columns

```sql
CREATE TABLE "CaseKeyJournalPin" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server-assigned identity of the pin.
    "CaseId" integer NOT NULL,
    -- The Case the transaction is pinned on; the pins are removed with the case.
    "EntityAnalysisModelInstanceEntryGuid" uuid NOT NULL,
    -- The archived transaction that is pinned, matching EntityAnalysisModelInstanceEntryGuid on Archive.
    "Pinned" smallint DEFAULT (1) NOT NULL,
    -- 1 while the transaction is pinned, 0 once it has been unpinned.
    "CreatedUser" text NOT NULL,
    -- The user who first pinned the transaction.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- When the transaction was first pinned (UTC).
    "UpdatedUser" text NOT NULL,
    -- The user who last pinned or unpinned the transaction.
    "UpdatedDate" timestamp without time zone NOT NULL,
    -- When the transaction was last pinned or unpinned (UTC).
    CONSTRAINT "PK_CaseKeyJournalPin" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseKeyJournalPin_CaseId_Case_Id" FOREIGN KEY ("CaseId") REFERENCES "Case" ("Id") ON DELETE CASCADE
);
COMMENT ON TABLE "CaseKeyJournalPin" IS 'Transactions an analyst has pinned in the Case Key Journal of a Case. A pinned transaction stays at the top of the journal in every lens and window and travels with the case as a fact, so everyone working the case sees the same ones. One row per case and transaction; unpinning sets Pinned to 0 rather than removing the row.';
```

## CaseKeyJournalPin indexes

```sql
CREATE UNIQUE INDEX "IX_CaseKeyJournalPin_CaseId_Guid" ON "CaseKeyJournalPin" USING btree ("CaseId", "EntityAnalysisModelInstanceEntryGuid");
```

## CaseKeyJournalPin relationships

The CaseKeyJournalPin table joins to these tables:

```text
"CaseKeyJournalPin"."CaseId" = "Case"."Id" (declared, many to one, "CaseKeyJournalPin" not readable by dynamic SQL)
```

The diagram of the CaseKeyJournalPin table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseKeyJournalPin["CaseKeyJournalPin (not readable by dynamic SQL)"] {
        bigint Id PK
        int CaseId FK
    }
    CaseKeyJournalPin }o--|| Case : "CaseId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseKeyJournalPin". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseKeyJournalPin code

The CaseKeyJournalPin table is mapped by the class `Jube.Data.Poco.CaseKeyJournalPin` in `Jube.Data/Poco/CaseKeyJournalPin.cs`.
