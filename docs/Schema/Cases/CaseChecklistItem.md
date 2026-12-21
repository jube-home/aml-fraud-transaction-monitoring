---
layout: default
title: CaseChecklistItem
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseChecklistItem

One checklist item as it stands on one case. A row is created only when the item is first shown on the case, from a CaseWorkflowChecklistItem of the checklists carried by the status the case is in, and is never deleted: an item whose show condition later fails is marked hidden, and a ticked item stays ticked. Names and Priority are copied from the definition when the item is first shown so that the case keeps its history if the definition is edited.

The CaseChecklistItem table is in the Cases area of the database schema and has 18 columns.

Dynamic SQL may not read the CaseChecklistItem table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseChecklistItem columns

```sql
CREATE TABLE "CaseChecklistItem" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseId" integer NOT NULL,
    -- The case the item is on. Joins Case on Id.
    "CaseWorkflowChecklistItemGuid" uuid NOT NULL,
    -- The definition the item came from. Joins CaseWorkflowChecklistItem on Guid. A case holds at most one row per definition.
    "CaseWorkflowChecklistGuid" uuid NOT NULL,
    -- The checklist the definition belonged to when the item was first shown. Joins CaseWorkflowChecklist on Guid.
    "CaseWorkflowStatusGuid" uuid NOT NULL,
    -- The status the case was in when the item was first shown. Only the items of the status the case is currently in count towards leaving it; rows of earlier statuses are kept as history.
    "ChecklistName" text,
    -- The name of the checklist when the item was first shown.
    "ItemName" text,
    -- The name of the item when it was first shown.
    "Priority" integer DEFAULT (0) NOT NULL,
    -- The Priority of the item when it was first shown; a lower number is listed first.
    "StateId" smallint NOT NULL,
    -- Where the item stands on the case: 1 Shown, the item is required and not yet ticked; 2 Hidden, the item is not required because its show condition is false or its definition is no longer in force; 3 Done, the item has been ticked and stays visible and ticked even if its show condition later fails.
    "FirstShownDate" timestamp without time zone NOT NULL,
    -- UTC. When the item was first shown on the case. The SLA clock starts here and is not restarted if the item is hidden and shown again.
    "ShownDate" timestamp without time zone NOT NULL,
    -- UTC. When the item was most recently shown on the case.
    "DueDate" timestamp without time zone,
    -- UTC. FirstShownDate plus the SlaMinutes of the definition, fixed when the item is first shown. Blank when the item has no SLA. An item that is not Done after this time has breached its SLA; one that is Done after it was completed late.
    "CompletedDate" timestamp without time zone,
    -- UTC. When the item was ticked, blank unless StateId is 3.
    "CompletedUser" text,
    -- Who ticked the item, blank unless StateId is 3.
    "LastEvaluatedDate" timestamp without time zone,
    -- UTC. When the show condition of the item was last evaluated for the case.
    "CreatedDate" timestamp without time zone NOT NULL,
    "UpdatedDate" timestamp without time zone,
    "SlaBreachedDate" timestamp without time zone,
    -- The UTC time at which the SLA breach of the item was first recorded, either by a reconcile, by the engine sweep or when the item was ticked after its DueDate. It is set once and never cleared, so the breach is recorded on the case timeline exactly once. Null means no breach has been recorded.
    CONSTRAINT "PK_CaseChecklistItem" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseChecklistItem" IS 'One checklist item as it stands on one case. A row is created only when the item is first shown on the case, from a CaseWorkflowChecklistItem of the checklists carried by the status the case is in, and is never deleted: an item whose show condition later fails is marked hidden, and a ticked item stays ticked. Names and Priority are copied from the definition when the item is first shown so that the case keeps its history if the definition is edited.';
```

## CaseChecklistItem indexes

```sql
CREATE INDEX "IX_CaseChecklistItem_CaseId_Status_Shown" ON "CaseChecklistItem" USING btree ("CaseId", "CaseWorkflowStatusGuid") WHERE "StateId" = 1;
CREATE INDEX "IX_CaseChecklistItem_OpenSlaDue" ON "CaseChecklistItem" USING btree ("DueDate", "Id") WHERE "StateId" = 1 AND "SlaBreachedDate" IS NULL AND "DueDate" IS NOT NULL;
CREATE UNIQUE INDEX "UX_CaseChecklistItem_CaseId_CaseWorkflowChecklistItemGuid" ON "CaseChecklistItem" USING btree ("CaseId", "CaseWorkflowChecklistItemGuid");
```

## CaseChecklistItem relationships

The CaseChecklistItem table joins to these tables:

```text
"CaseChecklistItem"."CaseId" = "Case"."Id" (by name, many to one, "CaseChecklistItem" not readable by dynamic SQL)
```

These tables join to the CaseChecklistItem table:

```text
"CaseChecklistEvent"."CaseChecklistItemId" = "CaseChecklistItem"."Id" (by name, many to zero or one, "CaseChecklistEvent" not readable by dynamic SQL, "CaseChecklistItem" not readable by dynamic SQL)
```

The diagram of the CaseChecklistItem table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseChecklistEvent["CaseChecklistEvent (not readable by dynamic SQL)"] {
        bigint CaseChecklistItemId
    }
    CaseChecklistItem["CaseChecklistItem (not readable by dynamic SQL)"] {
        bigint Id PK
        int CaseId
    }
    CaseChecklistEvent }o..o| CaseChecklistItem : "CaseChecklistItemId = Id, by name, not readable by dynamic SQL"
    CaseChecklistItem }o..|| Case : "CaseId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseChecklistEvent", "CaseChecklistItem". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseChecklistItem code

The CaseChecklistItem table is mapped by the class `Jube.Data.Poco.CaseChecklistItem` in `Jube.Data/Poco/CaseChecklistItem.cs`.
