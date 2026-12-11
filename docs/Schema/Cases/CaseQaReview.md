---
layout: default
title: CaseQaReview
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseQaReview

A quality review of a closed case that was picked for sampling: a second person judges how the case was handled and, when the triage agent made a recommendation, how good that recommendation was. Append only; the latest review of a case is current.

The CaseQaReview table is in the Cases area of the database schema and has 10 columns.

Dynamic SQL may not read the CaseQaReview table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseQaReview columns

```sql
CREATE TABLE "CaseQaReview" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    -- The tenant the case belongs to.
    "CaseId" integer NOT NULL,
    -- The case reviewed.
    "ReviewerUser" text NOT NULL,
    -- The reviewer, who is never the user who closed the case.
    "AnalystVerdictId" smallint NOT NULL,
    -- Enumeration (CaseQaVerdict): how the analyst handled the case. 1 Pass, 2 Fail, 3 Not applicable.
    "AgentVerdictId" smallint,
    -- Enumeration (CaseQaVerdict): how good the triage agent recommendation was. Empty when there was none.
    "CaseAgentRunGuid" uuid,
    -- The triage recommendation judged, when AgentVerdictId is given. Joins CaseAgentRun on Guid.
    "Comment" character varying(1000),
    -- Optional free text from the reviewer.
    "CreatedDate" timestamp without time zone NOT NULL,
    CONSTRAINT "PK_CaseQaReview" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseQaReview" IS 'A quality review of a closed case that was picked for sampling: a second person judges how the case was handled and, when the triage agent made a recommendation, how good that recommendation was. Append only; the latest review of a case is current.';
```

## CaseQaReview indexes

```sql
CREATE INDEX "IX_CaseQaReview_Case" ON "CaseQaReview" USING btree ("CaseId", "Id" DESC);
CREATE UNIQUE INDEX "IX_CaseQaReview_Guid" ON "CaseQaReview" USING btree ("Guid");
```

## CaseQaReview relationships

The CaseQaReview table joins to these tables:

```text
"CaseQaReview"."CaseId" = "Case"."Id" (by name, many to one, "CaseQaReview" not readable by dynamic SQL)
"CaseQaReview"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseQaReview" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the CaseQaReview table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseQaReview["CaseQaReview (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
        int CaseId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    CaseQaReview }o..|| Case : "CaseId = Id, by name, not readable by dynamic SQL"
    CaseQaReview }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseQaReview", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseQaReview code

The CaseQaReview table is mapped by the class `Jube.Data.Poco.CaseQaReview` in `Jube.Data/Poco/CaseQaReview.cs`.
