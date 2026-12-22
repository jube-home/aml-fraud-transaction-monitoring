---
layout: default
title: CaseSuppressionApproval
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseSuppressionApproval

One decision on one version of a request. It is recorded only for a request that awaits a decision of its own, which one approval decides; the maker cannot approve, and nobody approves a version twice. A request made now is applied at once and its override is approved on the model, so it records nothing here.

The CaseSuppressionApproval table is in the Cases area of the database schema and has 7 columns.

Dynamic SQL may read the CaseSuppressionApproval table.

## CaseSuppressionApproval columns

```sql
CREATE TABLE "CaseSuppressionApproval" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseSuppressionId" integer NOT NULL,
    -- The request the decision is about, matching CaseSuppression.Id.
    "SuppressionVersion" integer NOT NULL,
    -- The CaseSuppression version the decision applies to.
    "DecisionId" integer NOT NULL,
    -- 1 Approved, 2 Rejected, 3 Retracted, 4 Resubmitted.
    "Note" character varying(1000),
    -- Optional note, up to 1000 characters.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    CONSTRAINT "PK_CaseSuppressionApproval" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseSuppressionApproval_CaseSuppressionId_CaseSuppression_Id" FOREIGN KEY ("CaseSuppressionId") REFERENCES "CaseSuppression" ("Id")
);
COMMENT ON TABLE "CaseSuppressionApproval" IS 'One decision on one version of a request. It is recorded only for a request that awaits a decision of its own, which one approval decides; the maker cannot approve, and nobody approves a version twice. A request made now is applied at once and its override is approved on the model, so it records nothing here.';
```

## CaseSuppressionApproval indexes

```sql
CREATE INDEX "IX_CaseSuppressionApproval_CaseSuppressionId_SuppressionVersion" ON "CaseSuppressionApproval" USING btree ("CaseSuppressionId", "SuppressionVersion");
CREATE UNIQUE INDEX "UX_CaseSuppressionApproval_OneApprovalPerUser" ON "CaseSuppressionApproval" USING btree ("CaseSuppressionId", "SuppressionVersion", "CreatedUser") WHERE "DecisionId" = 1;
```

## CaseSuppressionApproval relationships

The CaseSuppressionApproval table joins to these tables:

```text
"CaseSuppressionApproval"."CaseSuppressionId" = "CaseSuppression"."Id" (declared, many to one)
```

The diagram of the CaseSuppressionApproval table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseSuppression {
        int Id PK
    }
    CaseSuppressionApproval {
        int Id PK
        int CaseSuppressionId FK
    }
    CaseSuppressionApproval }o--|| CaseSuppression : "CaseSuppressionId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseSuppressionApproval code

The CaseSuppressionApproval table is mapped by the class `Jube.Data.Poco.CaseSuppressionApproval` in `Jube.Data/Poco/CaseSuppressionApproval.cs`.
