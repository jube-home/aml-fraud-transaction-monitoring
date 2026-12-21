---
layout: default
title: CaseChecklistOverride
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseChecklistOverride

A supervisor's recorded grant that lets the holder of a case leave its current status, or close it, while checklist items that are shown are still not ticked. The grant is consumed by the move that uses it. Joins Case by CaseId. A grant is valid only while the case is still in CaseWorkflowStatusGuid; once the case has left that status the grant is dead and is never consumed. The override does not tick any item. The case holder can never grant one, and the user who granted it can never be the user who consumes it.

The CaseChecklistOverride table is in the Cases area of the database schema and has 9 columns.

Dynamic SQL may not read the CaseChecklistOverride table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseChecklistOverride columns

```sql
CREATE TABLE "CaseChecklistOverride" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseId" integer NOT NULL,
    -- The case the grant is for, matching Case.Id.
    "CaseWorkflowStatusGuid" uuid NOT NULL,
    -- The status the case was in when the grant was made; the grant is valid only while the case remains in it.
    "Reason" text NOT NULL,
    -- The mandatory reason the supervisor gave for overriding the gate.
    "OpenItemsJson" text,
    -- JSON array of the items, with CaseChecklistItem Id and name, that were shown and not ticked when the grant was made.
    "GrantedUser" text NOT NULL,
    -- The supervisor who granted the override; needs permission 71 and must not be the holder of the case.
    "GrantedDate" timestamp without time zone NOT NULL,
    -- When the supervisor granted the override (UTC).
    "ConsumedDate" timestamp without time zone,
    -- When the move that used the grant took place; null while the grant is still open. At most one grant per case and status is open at a time.
    "ConsumedUser" text,
    -- The user whose status move or close consumed the grant; never the user who granted it.
    CONSTRAINT "PK_CaseChecklistOverride" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseChecklistOverride" IS 'A supervisor''s recorded grant that lets the holder of a case leave its current status, or close it, while checklist items that are shown are still not ticked. The grant is consumed by the move that uses it. Joins Case by CaseId. A grant is valid only while the case is still in CaseWorkflowStatusGuid; once the case has left that status the grant is dead and is never consumed. The override does not tick any item. The case holder can never grant one, and the user who granted it can never be the user who consumes it.';
```

## CaseChecklistOverride indexes

```sql
CREATE INDEX "IX_CaseChecklistOverride_CaseId" ON "CaseChecklistOverride" USING btree ("CaseId");
CREATE UNIQUE INDEX "UX_CaseChecklistOverride_OpenGrant" ON "CaseChecklistOverride" USING btree ("CaseId", "CaseWorkflowStatusGuid") WHERE "ConsumedDate" IS NULL;
```

## CaseChecklistOverride relationships

The CaseChecklistOverride table joins to these tables:

```text
"CaseChecklistOverride"."CaseId" = "Case"."Id" (by name, many to one, "CaseChecklistOverride" not readable by dynamic SQL)
```

The diagram of the CaseChecklistOverride table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseChecklistOverride["CaseChecklistOverride (not readable by dynamic SQL)"] {
        bigint Id PK
        int CaseId
    }
    CaseChecklistOverride }o..|| Case : "CaseId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseChecklistOverride". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseChecklistOverride code

The CaseChecklistOverride table is mapped by the class `Jube.Data.Poco.CaseChecklistOverride` in `Jube.Data/Poco/CaseChecklistOverride.cs`.
