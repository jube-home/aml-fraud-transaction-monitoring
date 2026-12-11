---
layout: default
title: CaseResearchCitation
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseResearchCitation

A source a research record relies on. One research has many. The address is stored as written and never fetched.

The CaseResearchCitation table is in the Cases area of the database schema and has 7 columns.

Dynamic SQL may read the CaseResearchCitation table.

## CaseResearchCitation columns

```sql
CREATE TABLE "CaseResearchCitation" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseResearchId" integer NOT NULL,
    -- The research this source belongs to.
    "Title" character varying(300),
    -- Optional title of the source, up to 300 characters.
    "Url" character varying(2000) NOT NULL,
    -- The http or https address of the source, up to 2000 characters, no credentials. Never fetched by Jube.
    "RetrievedDate" timestamp without time zone NOT NULL,
    -- When the source was retrieved. Defaults to the time it was captured.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    CONSTRAINT "PK_CaseResearchCitation" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseResearchCitation_CaseResearchId_CaseResearch_Id" FOREIGN KEY ("CaseResearchId") REFERENCES "CaseResearch" ("Id")
);
COMMENT ON TABLE "CaseResearchCitation" IS 'A source a research record relies on. One research has many. The address is stored as written and never fetched.';
```

## CaseResearchCitation indexes

```sql
CREATE INDEX "IX_CaseResearchCitation_CaseResearchId" ON "CaseResearchCitation" USING btree ("CaseResearchId");
```

## CaseResearchCitation relationships

The CaseResearchCitation table joins to these tables:

```text
"CaseResearchCitation"."CaseResearchId" = "CaseResearch"."Id" (declared, many to one)
```

The diagram of the CaseResearchCitation table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseResearch {
        int Id PK
    }
    CaseResearchCitation {
        int Id PK
        int CaseResearchId FK
    }
    CaseResearchCitation }o--|| CaseResearch : "CaseResearchId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseResearchCitation code

The CaseResearchCitation table is mapped by the class `Jube.Data.Poco.CaseResearchCitation` in `Jube.Data/Poco/CaseResearchCitation.cs`.
