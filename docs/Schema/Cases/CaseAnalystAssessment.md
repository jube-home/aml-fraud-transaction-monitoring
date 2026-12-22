---
layout: default
title: CaseAnalystAssessment
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseAnalystAssessment

An analyst's own view of how likely a case is to be confirmed, kept beside the computed likelihood. It never replaces the computed value and never feeds the ranking. Append only; the latest row of a case that is not withdrawn is current.

The CaseAnalystAssessment table is in the Cases area of the database schema and has 12 columns.

Dynamic SQL may not read the CaseAnalystAssessment table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseAnalystAssessment columns

```sql
CREATE TABLE "CaseAnalystAssessment" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    -- The tenant the case belongs to.
    "CaseId" integer NOT NULL,
    -- The case assessed.
    "LikelihoodId" smallint NOT NULL,
    -- Enumeration (CaseAnalystLikelihood): the analyst's view. 1 Low, 2 Medium, 3 High.
    "Reason" character varying(1000) NOT NULL,
    -- Why the analyst holds this view.
    "ComputedSequence" integer,
    -- The Sequence of the CaseRiskAssessment in force when the view was recorded. Empty when the case had not been assessed.
    "ComputedLikelihoodProbability" double precision,
    -- The computed likelihood in force when the view was recorded, 0 to 1, so the two can be compared later.
    "CreatedUser" text NOT NULL,
    -- The analyst who recorded the view.
    "CreatedDate" timestamp without time zone NOT NULL,
    "WithdrawnUser" text,
    -- The analyst who withdrew the view; always its author.
    "WithdrawnDate" timestamp without time zone,
    -- When the view was withdrawn. Empty while it stands.
    CONSTRAINT "PK_CaseAnalystAssessment" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseAnalystAssessment" IS 'An analyst''s own view of how likely a case is to be confirmed, kept beside the computed likelihood. It never replaces the computed value and never feeds the ranking. Append only; the latest row of a case that is not withdrawn is current.';
```

## CaseAnalystAssessment indexes

```sql
CREATE INDEX "IX_CaseAnalystAssessment_Case" ON "CaseAnalystAssessment" USING btree ("CaseId", "Id" DESC);
CREATE UNIQUE INDEX "IX_CaseAnalystAssessment_Guid" ON "CaseAnalystAssessment" USING btree ("Guid");
```

## CaseAnalystAssessment relationships

The CaseAnalystAssessment table joins to these tables:

```text
"CaseAnalystAssessment"."CaseId" = "Case"."Id" (by name, many to one, "CaseAnalystAssessment" not readable by dynamic SQL)
"CaseAnalystAssessment"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseAnalystAssessment" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the CaseAnalystAssessment table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseAnalystAssessment["CaseAnalystAssessment (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
        int CaseId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    CaseAnalystAssessment }o..|| Case : "CaseId = Id, by name, not readable by dynamic SQL"
    CaseAnalystAssessment }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseAnalystAssessment", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseAnalystAssessment code

The CaseAnalystAssessment table is mapped by the class `Jube.Data.Poco.CaseAnalystAssessment` in `Jube.Data/Poco/CaseAnalystAssessment.cs`.
