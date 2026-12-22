---
layout: default
title: CaseSuppression
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseSuppression

A request, made from a case, to suppress or force an override key and value on models and activation rules. Nothing reaches the engine until enough different people have approved it; approval applies it through the override services in one transaction. The override tables are untouched until then. Not a kind of note and not an extension of the override tables.

The CaseSuppression table is in the Cases area of the database schema and has 25 columns.

Dynamic SQL may read the CaseSuppression table.

## CaseSuppression columns

```sql
CREATE TABLE "CaseSuppression" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "Version" integer DEFAULT (1) NOT NULL,
    -- Increases each time the maker resubmits; each version has its own approvals.
    "CountInCase" integer DEFAULT (0) NOT NULL,
    -- Transactions in the case key journal (and merged lanes) that carried the value when the request was made.
    "FirstSeenDate" timestamp without time zone,
    -- Earliest of those transactions.
    "LastSeenDate" timestamp without time zone,
    -- Latest of those transactions.
    "WiderCountStateId" integer DEFAULT (2) NOT NULL,
    -- Whether the wider count could be made. 1 Counted, 2 NotIndexed (the archive index for the key was not ready, the wider impact was unknown).
    "WiderTransactions" integer,
    -- Transactions in the model archive carrying the value, capped; null when not counted.
    "WiderKeys" integer,
    -- Distinct case keys among those transactions, capped; null when not counted.
    "WiderCapped" smallint DEFAULT (0) NOT NULL,
    -- 1 when the wider count stopped at its cap and the true figure is higher.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    -- The maker. For AskJooby, the user it acted for.
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "DecidedDate" timestamp without time zone,
    -- When the request was approved or rejected (UTC). Null while it is undecided.
    "DecidedUser" text,
    -- The user whose decision last moved the request: the approver, the rejecter or the retracting maker.
    CONSTRAINT "PK_CaseSuppression" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseSuppression_CaseId_Case_Id" FOREIGN KEY ("CaseId") REFERENCES "Case" ("Id")
);
COMMENT ON TABLE "CaseSuppression" IS 'A request, made from a case, to suppress or force an override key and value on models and activation rules. Nothing reaches the engine until enough different people have approved it; approval applies it through the override services in one transaction. The override tables are untouched until then. Not a kind of note and not an extension of the override tables.';
```

## CaseSuppression indexes

```sql
CREATE INDEX "IX_CaseSuppression_CaseId" ON "CaseSuppression" USING btree ("CaseId");
CREATE INDEX "IX_CaseSuppression_CaseKey_CaseKeyValue" ON "CaseSuppression" USING btree ("CaseKey", "CaseKeyValue");
CREATE INDEX "IX_CaseSuppression_StateId_CreatedDate" ON "CaseSuppression" USING btree ("StateId", "CreatedDate");
```

## CaseSuppression relationships

The CaseSuppression table joins to these tables:

```text
"CaseSuppression"."CaseId" = "Case"."Id" (declared, many to one)
```

These tables join to the CaseSuppression table:

```text
"CaseSuppressionApproval"."CaseSuppressionId" = "CaseSuppression"."Id" (declared, many to one)
"CaseSuppressionTarget"."CaseSuppressionId" = "CaseSuppression"."Id" (declared, many to one)
"CaseSuppressionTransaction"."CaseSuppressionId" = "CaseSuppression"."Id" (declared, many to one)
"CaseSuppressionVersion"."CaseSuppressionId" = "CaseSuppression"."Id" (declared, many to one)
```

The diagram of the CaseSuppression table shows it with 5 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseSuppression {
        int Id PK
        int CaseId FK
    }
    CaseSuppressionApproval {
        int CaseSuppressionId FK
    }
    CaseSuppressionTarget {
        int CaseSuppressionId FK
    }
    CaseSuppressionTransaction {
        int CaseSuppressionId FK
    }
    CaseSuppressionVersion {
        int CaseSuppressionId FK
    }
    CaseSuppression }o--|| Case : "CaseId = Id, declared"
    CaseSuppressionApproval }o--|| CaseSuppression : "CaseSuppressionId = Id, declared"
    CaseSuppressionTarget }o--|| CaseSuppression : "CaseSuppressionId = Id, declared"
    CaseSuppressionTransaction }o--|| CaseSuppression : "CaseSuppressionId = Id, declared"
    CaseSuppressionVersion }o--|| CaseSuppression : "CaseSuppressionId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseSuppression code

The CaseSuppression table is mapped by the class `Jube.Data.Poco.CaseSuppression` in `Jube.Data/Poco/CaseSuppression.cs`.
