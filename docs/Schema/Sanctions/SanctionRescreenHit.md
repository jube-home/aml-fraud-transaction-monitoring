---
layout: default
title: SanctionRescreenHit
parent: Sanctions Tables
grand_parent: Database Schema
generated: schema-constitution
---

# SanctionRescreenHit

A name that was screened earlier and matches a sanction entry that arrived with a later list update, found by the rescreen. One row per tenant, name and entry.

The SanctionRescreenHit table is in the Sanctions area of the database schema and has 12 columns.

Dynamic SQL may not read the SanctionRescreenHit table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## SanctionRescreenHit columns

```sql
CREATE TABLE "SanctionRescreenHit" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "RunId" integer NOT NULL,
    -- The rescreen run that found the hit, matching SanctionRescreenRun.Id.
    "TenantRegistryId" integer NOT NULL,
    "EntityAnalysisModelId" integer NOT NULL,
    -- The model whose transaction screened the name, matching EntityAnalysisModel.Id.
    "ScreenedName" character varying(500) NOT NULL,
    -- The name as it was screened in the transaction.
    "NameKey" character varying(500) NOT NULL,
    -- The screened name folded and tokenised the way the matcher does, tokens sorted.
    "SanctionEntryId" integer NOT NULL,
    -- The sanction entry the name matches, matching SanctionEntry.Id.
    "SanctionEntrySourceId" integer NOT NULL,
    -- The list the entry belongs to, matching SanctionEntrySource.Id.
    "SanctionEntryReference" character varying(500) NOT NULL,
    -- The reference of the entry on its list.
    "ListedName" character varying(500) NOT NULL,
    -- The listed name of the new entry as held by the matcher, folded and lower case.
    "Distance" integer NOT NULL,
    -- The edit distance of the match, the worst distance across its tokens.
    "CreatedDate" timestamp without time zone NOT NULL,
    CONSTRAINT "PK_SanctionRescreenHit" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "SanctionRescreenHit" IS 'A name that was screened earlier and matches a sanction entry that arrived with a later list update, found by the rescreen. One row per tenant, name and entry.';
```

## SanctionRescreenHit indexes

```sql
CREATE INDEX "IX_SanctionRescreenHit_CreatedDate" ON "SanctionRescreenHit" USING btree ("CreatedDate");
CREATE UNIQUE INDEX "IX_SanctionRescreenHit_Once" ON "SanctionRescreenHit" USING btree ("TenantRegistryId", "NameKey", "SanctionEntryId");
```

## SanctionRescreenHit relationships

The SanctionRescreenHit table joins to these tables:

```text
"SanctionRescreenHit"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "SanctionRescreenHit" not readable by dynamic SQL)
"SanctionRescreenHit"."SanctionEntryId" = "SanctionEntry"."Id" (by name, many to one, "SanctionRescreenHit" not readable by dynamic SQL)
"SanctionRescreenHit"."SanctionEntrySourceId" = "SanctionEntrySource"."Id" (by name, many to one, "SanctionRescreenHit" not readable by dynamic SQL)
"SanctionRescreenHit"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "SanctionRescreenHit" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the SanctionRescreenHit table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    SanctionEntry {
        int Id PK
    }
    SanctionEntrySource {
        int Id PK
    }
    SanctionRescreenHit["SanctionRescreenHit (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
        int EntityAnalysisModelId
        int SanctionEntryId
        int SanctionEntrySourceId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    SanctionRescreenHit }o..|| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
    SanctionRescreenHit }o..|| SanctionEntry : "SanctionEntryId = Id, by name, not readable by dynamic SQL"
    SanctionRescreenHit }o..|| SanctionEntrySource : "SanctionEntrySourceId = Id, by name, not readable by dynamic SQL"
    SanctionRescreenHit }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "SanctionRescreenHit", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## SanctionRescreenHit code

The SanctionRescreenHit table is mapped by the class `Jube.Data.Poco.SanctionRescreenHit` in `Jube.Data/Poco/SanctionRescreenHit.cs`.
