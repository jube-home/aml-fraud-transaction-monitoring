---
layout: default
title: CaseAgentReplayResultNote
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseAgentReplayResultNote

A note written by a person auditing one result of a replay. A result has any number of notes; a note is never changed or removed.

The CaseAgentReplayResultNote table is in the Cases area of the database schema and has 5 columns.

Dynamic SQL may not read the CaseAgentReplayResultNote table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseAgentReplayResultNote columns

```sql
CREATE TABLE "CaseAgentReplayResultNote" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseAgentReplayResultId" bigint NOT NULL,
    -- The audited result. Joins CaseAgentReplayResult on Id.
    "Note" character varying(2000) NOT NULL,
    -- The note, as written.
    "CreatedUser" text NOT NULL,
    "CreatedDate" timestamp without time zone NOT NULL,
    CONSTRAINT "PK_CaseAgentReplayResultNote" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseAgentReplayResultNote" IS 'A note written by a person auditing one result of a replay. A result has any number of notes; a note is never changed or removed.';
```

## CaseAgentReplayResultNote indexes

```sql
CREATE INDEX "IX_CaseAgentReplayResultNote_Result" ON "CaseAgentReplayResultNote" USING btree ("CaseAgentReplayResultId", "Id");
```

## CaseAgentReplayResultNote relationships

The CaseAgentReplayResultNote table joins to these tables:

```text
"CaseAgentReplayResultNote"."CaseAgentReplayResultId" = "CaseAgentReplayResult"."Id" (by name, many to one, "CaseAgentReplayResultNote" not readable by dynamic SQL, "CaseAgentReplayResult" not readable by dynamic SQL)
```

The diagram of the CaseAgentReplayResultNote table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseAgentReplayResult["CaseAgentReplayResult (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CaseAgentReplayResultNote["CaseAgentReplayResultNote (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint CaseAgentReplayResultId
    }
    CaseAgentReplayResultNote }o..|| CaseAgentReplayResult : "CaseAgentReplayResultId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseAgentReplayResult", "CaseAgentReplayResultNote". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseAgentReplayResultNote code

The CaseAgentReplayResultNote table is mapped by the class `Jube.Data.Poco.CaseAgentReplayResultNote` in `Jube.Data/Poco/CaseAgentReplayResultNote.cs`.
