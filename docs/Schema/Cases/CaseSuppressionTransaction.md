---
layout: default
title: CaseSuppressionTransaction
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseSuppressionTransaction

The evidence for a request: the archive transactions the analyst ticked as the reason for suppressing. Kept so the case and the approver see the same context.

The CaseSuppressionTransaction table is in the Cases area of the database schema and has 5 columns.

Dynamic SQL may read the CaseSuppressionTransaction table.

## CaseSuppressionTransaction columns

```sql
CREATE TABLE "CaseSuppressionTransaction" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseSuppressionId" integer NOT NULL,
    -- The request the transaction is evidence for, matching CaseSuppression.Id.
    "ArchiveId" bigint NOT NULL,
    -- The Archive row. Verified on request to be in the case journal scope and to carry the value.
    "ReferenceDate" timestamp without time zone,
    -- The reference date of the transaction when the request was made.
    "LaneKey" text,
    -- The merged journal key the transaction came from, or null for the case key itself.
    CONSTRAINT "PK_CaseSuppressionTransaction" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseSuppressionTransaction_CaseSuppressionId_CaseSuppression" FOREIGN KEY ("CaseSuppressionId") REFERENCES "CaseSuppression" ("Id")
);
COMMENT ON TABLE "CaseSuppressionTransaction" IS 'The evidence for a request: the archive transactions the analyst ticked as the reason for suppressing. Kept so the case and the approver see the same context.';
```

## CaseSuppressionTransaction indexes

```sql
CREATE INDEX "IX_CaseSuppressionTransaction_CaseSuppressionId" ON "CaseSuppressionTransaction" USING btree ("CaseSuppressionId");
```

## CaseSuppressionTransaction relationships

The CaseSuppressionTransaction table joins to these tables:

```text
"CaseSuppressionTransaction"."ArchiveId" = "Archive"."Id" (by name, many to one)
"CaseSuppressionTransaction"."CaseSuppressionId" = "CaseSuppression"."Id" (declared, many to one)
```

The diagram of the CaseSuppressionTransaction table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Archive {
        bigint Id PK
    }
    CaseSuppression {
        int Id PK
    }
    CaseSuppressionTransaction {
        int Id PK
        int CaseSuppressionId FK
        bigint ArchiveId
    }
    CaseSuppressionTransaction }o..|| Archive : "ArchiveId = Id, by name"
    CaseSuppressionTransaction }o--|| CaseSuppression : "CaseSuppressionId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseSuppressionTransaction code

The CaseSuppressionTransaction table is mapped by the class `Jube.Data.Poco.CaseSuppressionTransaction` in `Jube.Data/Poco/CaseSuppressionTransaction.cs`.
