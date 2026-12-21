---
layout: default
title: CaseSuppressionVersion
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseSuppressionVersion

The earlier state of a CaseSuppression recorded each time it is updated; the live row is in CaseSuppression.

The CaseSuppressionVersion table is in the Cases area of the database schema and has 26 columns.

Dynamic SQL may read the CaseSuppressionVersion table.

## CaseSuppressionVersion columns

CaseSuppressionVersion: columns 1 to 13 of 26.

```sql
CREATE TABLE "CaseSuppressionVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseSuppressionId" integer NOT NULL,
    -- The request this earlier state belongs to.
    "CaseId" integer NOT NULL,
    -- The case the request was made from; tenant and role visibility follow the case.
    "CaseKey" text,
    -- Copied from the case.
    "CaseKeyValue" text,
    -- Copied from the case.
    "OverrideKey" character varying(256) NOT NULL,
    -- The name of the request XPath (flagged Enable Override) the suppression matches on, for example an IP address field.
    "OverrideKeyValue" character varying(256) NOT NULL,
    -- The value of the override key, resolved by the server from the case journal, never supplied freely by the browser.
    "PathId" integer DEFAULT (1) NOT NULL,
    -- How the key was chosen. 1 CaseKey (the case key and value of the case itself), 2 Transaction (a value picked from the distinct values of the case key journal).
    "Reason" text,
    -- Why, required. Pre-filled by the interface from facts, editable.
    "ExpiryDate" timestamp without time zone NOT NULL,
    -- When the override created on approval is removed by the engine. Required and in the future when requested. Requests do not lapse.
    "StateId" integer DEFAULT (1) NOT NULL,
    -- Where the request is. 1 Pending (awaiting approval, no engine effect), 2 Approved (applied), 3 Rejected (a version ended by a rejection), 4 Retracted (withdrawn by the maker). Whether an approved request has since expired or been removed is resolved against the override rows, not stored.
    "SourceId" integer DEFAULT (1) NOT NULL,
    -- Who raised it. 1 User (a person through the Decide Suppress lightbox), 2 AskJooby (the chat agent, for the calling user). Only the server sets it.
    "Version" integer DEFAULT (1) NOT NULL
    -- Increases each time the maker resubmits; each version has its own approvals.
);
COMMENT ON TABLE "CaseSuppressionVersion" IS 'The earlier state of a CaseSuppression recorded each time it is updated; the live row is in CaseSuppression.';
```

CaseSuppressionVersion: columns 14 to 26 of 26.

```sql
ALTER TABLE "CaseSuppressionVersion" ADD COLUMN "CountInCase" integer DEFAULT (0) NOT NULL;
-- Transactions in the case key journal (and merged lanes) that carried the value when the request was made.
ALTER TABLE "CaseSuppressionVersion" ADD COLUMN "FirstSeenDate" timestamp without time zone;
-- Earliest of those transactions.
ALTER TABLE "CaseSuppressionVersion" ADD COLUMN "LastSeenDate" timestamp without time zone;
-- Latest of those transactions.
ALTER TABLE "CaseSuppressionVersion" ADD COLUMN "WiderCountStateId" integer DEFAULT (2) NOT NULL;
-- Whether the wider count could be made. 1 Counted, 2 NotIndexed (the archive index for the key was not ready, the wider impact was unknown).
ALTER TABLE "CaseSuppressionVersion" ADD COLUMN "WiderTransactions" integer;
-- Transactions in the model archive carrying the value, capped; null when not counted.
ALTER TABLE "CaseSuppressionVersion" ADD COLUMN "WiderKeys" integer;
-- Distinct case keys among those transactions, capped; null when not counted.
ALTER TABLE "CaseSuppressionVersion" ADD COLUMN "WiderCapped" smallint DEFAULT (0) NOT NULL;
-- 1 when the wider count stopped at its cap and the true figure is higher.
ALTER TABLE "CaseSuppressionVersion" ADD COLUMN "CreatedDate" timestamp without time zone;
ALTER TABLE "CaseSuppressionVersion" ADD COLUMN "CreatedUser" text;
-- The maker. For AskJooby, the user it acted for.
ALTER TABLE "CaseSuppressionVersion" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "CaseSuppressionVersion" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "CaseSuppressionVersion" ADD COLUMN "DecidedDate" timestamp without time zone;
-- When the request was approved or rejected (UTC). Null while it is undecided.
ALTER TABLE "CaseSuppressionVersion" ADD COLUMN "DecidedUser" text;
-- The user whose decision last moved the request: the approver, the rejecter or the retracting maker.
```

CaseSuppressionVersion: constraints.

```sql
ALTER TABLE "CaseSuppressionVersion" ADD CONSTRAINT "PK_CaseSuppressionVersion" PRIMARY KEY ("Id");
ALTER TABLE "CaseSuppressionVersion" ADD CONSTRAINT "FK_CaseSuppressionVersion_CaseSuppressionId_CaseSuppression_Id" FOREIGN KEY ("CaseSuppressionId") REFERENCES "CaseSuppression" ("Id");
```

## CaseSuppressionVersion indexes

```sql
CREATE INDEX "IX_CaseSuppressionVersion_CaseSuppressionId" ON "CaseSuppressionVersion" USING btree ("CaseSuppressionId");
```

## CaseSuppressionVersion relationships

The CaseSuppressionVersion table joins to these tables:

```text
"CaseSuppressionVersion"."CaseId" = "Case"."Id" (by name, many to one)
"CaseSuppressionVersion"."CaseSuppressionId" = "CaseSuppression"."Id" (declared, many to one)
```

The diagram of the CaseSuppressionVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseSuppression {
        int Id PK
    }
    CaseSuppressionVersion {
        int Id PK
        int CaseSuppressionId FK
        int CaseId
    }
    CaseSuppressionVersion }o..|| Case : "CaseId = Id, by name"
    CaseSuppressionVersion }o--|| CaseSuppression : "CaseSuppressionId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseSuppressionVersion code

The CaseSuppressionVersion table is mapped by the class `Jube.Data.Poco.CaseSuppressionVersion` in `Jube.Data/Poco/CaseSuppressionVersion.cs`.
