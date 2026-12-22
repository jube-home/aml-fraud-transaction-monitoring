---
layout: default
title: CaseResearch
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseResearch

Research captured on a case: a topic, what was found, and the sources the findings rely on. Append-only and rolled up to the case key and value like notes, but a record of its own, not a kind of note.

The CaseResearch table is in the Cases area of the database schema and has 9 columns.

Dynamic SQL may read the CaseResearch table.

## CaseResearch columns

```sql
CREATE TABLE "CaseResearch" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseId" integer NOT NULL,
    -- The case the research was captured on; tenant and role visibility follow the case.
    "CaseKey" text,
    -- Copied from the case so research is listed by Case Key and Value.
    "CaseKeyValue" text,
    -- Copied from the case.
    "Topic" character varying(500),
    -- The topic or question researched, up to 500 characters.
    "Findings" text,
    -- What the research found, sanitised like a note.
    "SourceId" integer DEFAULT (1) NOT NULL,
    -- Who captured it. 1 User (a person, through the Decide Research lightbox), 2 AskJooby (the chat agent, for the calling user). Only the server sets it.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    -- The user the research was captured by or, for AskJooby, for.
    CONSTRAINT "PK_CaseResearch" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseResearch_CaseId_Case_Id" FOREIGN KEY ("CaseId") REFERENCES "Case" ("Id")
);
COMMENT ON TABLE "CaseResearch" IS 'Research captured on a case: a topic, what was found, and the sources the findings rely on. Append-only and rolled up to the case key and value like notes, but a record of its own, not a kind of note.';
```

## CaseResearch indexes

```sql
CREATE INDEX "IX_CaseResearch_CaseId_Id" ON "CaseResearch" USING btree ("CaseId", "Id");
CREATE INDEX "IX_CaseResearch_CaseKey_CaseKeyValue" ON "CaseResearch" USING btree ("CaseKey", "CaseKeyValue");
```

## CaseResearch relationships

The CaseResearch table joins to these tables:

```text
"CaseResearch"."CaseId" = "Case"."Id" (declared, many to one)
```

These tables join to the CaseResearch table:

```text
"CaseFile"."CaseResearchId" = "CaseResearch"."Id" (declared, many to zero or one)
"CaseResearchCitation"."CaseResearchId" = "CaseResearch"."Id" (declared, many to one)
```

The diagram of the CaseResearch table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseFile {
        int CaseResearchId FK
    }
    CaseResearch {
        int Id PK
        int CaseId FK
    }
    CaseResearchCitation {
        int CaseResearchId FK
    }
    CaseFile }o--o| CaseResearch : "CaseResearchId = Id, declared"
    CaseResearch }o--|| Case : "CaseId = Id, declared"
    CaseResearchCitation }o--|| CaseResearch : "CaseResearchId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseResearch code

The CaseResearch table is mapped by the class `Jube.Data.Poco.CaseResearch` in `Jube.Data/Poco/CaseResearch.cs`.
