---
layout: default
title: SanctionExemption
parent: Sanctions Tables
grand_parent: Database Schema
generated: schema-constitution
---

# SanctionExemption

A good-guy entry: a screened name that an analyst has judged is not the sanctioned entity it matched. Needs a second person to approve before it takes effect. While approved and unexpired, that entry is left out of the matches for that name in that tenant.

The SanctionExemption table is in the Sanctions area of the database schema and has 17 columns.

Dynamic SQL may not read the SanctionExemption table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## SanctionExemption columns

```sql
CREATE TABLE "SanctionExemption" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "ScreenedName" character varying(500) NOT NULL,
    -- The name as it was screened, kept for display.
    "NameKey" character varying(500) NOT NULL,
    -- The screened name folded and tokenised the way the matcher does, tokens sorted, so spelling variants in case, punctuation and word order are the same key.
    "SanctionEntrySourceId" integer NOT NULL,
    -- The sanction list (SanctionEntrySource.Id) the exempted entry belongs to.
    "SanctionEntryReference" character varying(500) NOT NULL,
    -- The reference of the exempted entry within its list, for example the SDN number.
    "Reason" character varying(1000) NOT NULL,
    -- Why the match is judged not to be the sanctioned entity. Required.
    "ExpiryDate" timestamp without time zone,
    -- When the exemption lapses (UTC). Null means it does not lapse.
    "StateId" smallint NOT NULL,
    -- Enumeration (SanctionExemptionState): 1 Pending approval, 2 Approved, 3 Rejected, 4 Retracted.
    "RequestedUser" text NOT NULL,
    -- Who asked for the exemption. The same person can never approve it.
    "RequestedDate" timestamp without time zone NOT NULL,
    -- When the exemption was asked for (UTC).
    "DecidedUser" text,
    -- Who approved or rejected it. Never overwritten by a retraction, so an approved exemption that is later retracted still says who approved it. Null while it is undecided.
    "DecidedDate" timestamp without time zone,
    -- When the exemption was approved or rejected (UTC). Null while it is undecided.
    "DecisionNote" character varying(1000),
    -- The note recorded with the decision.
    "RetractedUser" character varying,
    -- Who retracted it, whether it was still pending or already approved. Null while it has not been retracted.
    "RetractedDate" timestamp without time zone,
    -- When it was retracted (UTC). Null while it has not been retracted.
    CONSTRAINT "PK_SanctionExemption" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "SanctionExemption" IS 'A good-guy entry: a screened name that an analyst has judged is not the sanctioned entity it matched. Needs a second person to approve before it takes effect. While approved and unexpired, that entry is left out of the matches for that name in that tenant.';
```

## SanctionExemption indexes

```sql
CREATE UNIQUE INDEX "IX_SanctionExemption_Live" ON "SanctionExemption" USING btree ("TenantRegistryId", "NameKey", "SanctionEntrySourceId", "SanctionEntryReference") WHERE "StateId" IN (1, 2);
CREATE INDEX "IX_SanctionExemption_Tenant" ON "SanctionExemption" USING btree ("TenantRegistryId", "StateId");
```

## SanctionExemption relationships

The SanctionExemption table joins to these tables:

```text
"SanctionExemption"."SanctionEntrySourceId" = "SanctionEntrySource"."Id" (by name, many to one, "SanctionExemption" not readable by dynamic SQL)
"SanctionExemption"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "SanctionExemption" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the SanctionExemption table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    SanctionEntrySource {
        int Id PK
    }
    SanctionExemption["SanctionExemption (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
        int SanctionEntrySourceId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    SanctionExemption }o..|| SanctionEntrySource : "SanctionEntrySourceId = Id, by name, not readable by dynamic SQL"
    SanctionExemption }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "SanctionExemption", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## SanctionExemption code

The SanctionExemption table is mapped by the class `Jube.Data.Poco.SanctionExemption` in `Jube.Data/Poco/SanctionExemption.cs`.
