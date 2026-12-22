---
layout: default
title: CaseChecklistEvent
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseChecklistEvent

Append-only audit of everything that happens to the checklist items of a case: shown, hidden, ticked, unticked, failed validation, the gate blocking or being overridden or bypassed, and SLA breach. A row is never deleted and is never changed after it is written, apart from CaseEventId being set once when the matching timeline row has been written. Shown and hidden rows are also written to the case timeline as CaseEvent rows, linked by CaseEventId.

The CaseChecklistEvent table is in the Cases area of the database schema and has 9 columns.

Dynamic SQL may not read the CaseChecklistEvent table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseChecklistEvent columns

```sql
CREATE TABLE "CaseChecklistEvent" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseId" integer NOT NULL,
    -- The case the action happened on. Joins Case on Id.
    "CaseChecklistItemId" bigint,
    -- The CaseChecklistItem the action was on. Blank for actions that are about the case as a whole, such as the gate blocking a move.
    "CaseWorkflowChecklistItemGuid" uuid,
    -- The definition of the item the action was on, when there is one.
    "ActionId" smallint NOT NULL,
    -- What happened: 1 Shown, 2 Hidden, 3 Checked, 4 Unchecked, 5 ValidationFailed, 6 GateBlocked, 7 GateOverridden, 8 GateBypassed, 9 SlaBreached.
    "Actor" text,
    -- Who did it: a user name, or System, Case creation, Case escalation or AskJooby when no person did.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the action happened.
    "Detail" text,
    -- Why or how: the outcome of the show or validate SQL, the reason a supervisor gave for an override, or the items that were still open when the gate acted.
    "CaseEventId" integer,
    -- The CaseEvent row written to the case timeline for this action, when there is one. Joins CaseEvent on Id.
    CONSTRAINT "PK_CaseChecklistEvent" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseChecklistEvent" IS 'Append-only audit of everything that happens to the checklist items of a case: shown, hidden, ticked, unticked, failed validation, the gate blocking or being overridden or bypassed, and SLA breach. A row is never deleted and is never changed after it is written, apart from CaseEventId being set once when the matching timeline row has been written. Shown and hidden rows are also written to the case timeline as CaseEvent rows, linked by CaseEventId.';
```

## CaseChecklistEvent indexes

```sql
CREATE INDEX "IX_CaseChecklistEvent_CaseId_CreatedDate" ON "CaseChecklistEvent" USING btree ("CaseId", "CreatedDate");
CREATE INDEX "IX_CaseChecklistEvent_CreatedDate" ON "CaseChecklistEvent" USING btree ("CreatedDate");
```

## CaseChecklistEvent relationships

The CaseChecklistEvent table joins to these tables:

```text
"CaseChecklistEvent"."CaseId" = "Case"."Id" (by name, many to one, "CaseChecklistEvent" not readable by dynamic SQL)
"CaseChecklistEvent"."CaseChecklistItemId" = "CaseChecklistItem"."Id" (by name, many to zero or one, "CaseChecklistEvent" not readable by dynamic SQL, "CaseChecklistItem" not readable by dynamic SQL)
"CaseChecklistEvent"."CaseEventId" = "CaseEvent"."Id" (by name, many to zero or one, "CaseChecklistEvent" not readable by dynamic SQL)
```

The diagram of the CaseChecklistEvent table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseChecklistEvent["CaseChecklistEvent (not readable by dynamic SQL)"] {
        bigint Id PK
        int CaseId
        bigint CaseChecklistItemId
        int CaseEventId
    }
    CaseChecklistItem["CaseChecklistItem (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CaseEvent {
        int Id PK
    }
    CaseChecklistEvent }o..|| Case : "CaseId = Id, by name, not readable by dynamic SQL"
    CaseChecklistEvent }o..o| CaseChecklistItem : "CaseChecklistItemId = Id, by name, not readable by dynamic SQL"
    CaseChecklistEvent }o..o| CaseEvent : "CaseEventId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseChecklistEvent", "CaseChecklistItem". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseChecklistEvent code

The CaseChecklistEvent table is mapped by the class `Jube.Data.Poco.CaseChecklistEvent` in `Jube.Data/Poco/CaseChecklistEvent.cs`.
