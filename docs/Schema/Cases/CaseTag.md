---
layout: default
title: CaseTag
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseTag

A tag applied to a case from the case manager, the case-level twin of ArchiveTag; the graph distance cycle seeds proximity-to-tag from both. Soft deleted, never removed.

The CaseTag table is in the Cases area of the database schema and has 9 columns.

Dynamic SQL may not read the CaseTag table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseTag columns

```sql
CREATE TABLE "CaseTag" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseId" integer NOT NULL,
    -- The case the tag is applied to, matching Case.Id.
    "Name" text NOT NULL,
    -- The tag name, from the model's EntityAnalysisModelTag vocabulary.
    "Version" integer,
    "CreatedUser" text,
    "CreatedDate" timestamp without time zone,
    "Deleted" smallint,
    "DeletedUser" text,
    "DeletedDate" timestamp without time zone,
    CONSTRAINT "CaseTag_pkey" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseTag" IS 'A tag applied to a case from the case manager, the case-level twin of ArchiveTag; the graph distance cycle seeds proximity-to-tag from both. Soft deleted, never removed.';
```

## CaseTag indexes

```sql
CREATE INDEX "IX_CaseTag_Case" ON "CaseTag" USING btree ("CaseId", "Deleted");
```

## CaseTag relationships

The CaseTag table joins to these tables:

```text
"CaseTag"."CaseId" = "Case"."Id" (by name, many to one, "CaseTag" not readable by dynamic SQL)
```

The diagram of the CaseTag table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseTag["CaseTag (not readable by dynamic SQL)"] {
        bigint Id PK
        int CaseId
    }
    CaseTag }o..|| Case : "CaseId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseTag". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseTag code

The CaseTag table is mapped by the class `Jube.Data.Poco.CaseTag` in `Jube.Data/Poco/CaseTag.cs`.
