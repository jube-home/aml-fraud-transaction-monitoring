---
layout: default
title: AskJoobyConversation
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyConversation

One Ask Jooby conversation, owned by a tenant and a user. The messages are in AskJoobyMessage.

The AskJoobyConversation table is in the Ask Jooby area of the database schema and has 15 columns.

Dynamic SQL may read the AskJoobyConversation table.

## AskJoobyConversation columns

```sql
CREATE TABLE "AskJoobyConversation" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer,
    "Guid" uuid,
    "Title" character varying(255),
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" character varying(255),
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" character varying(255),
    "Version" integer,
    "TurnClaimToken" character varying(32),
    -- Held by the node that is running a turn on this conversation, and cleared when the turn ends. It is what stops a second message that reaches a different node from starting a competing turn on the same conversation: a node may only start a turn after it has set this column while it was empty or stale, in one conditional update. Null when no turn is running.
    "TurnClaimDate" timestamp without time zone,
    -- When the holder of TurnClaimToken last refreshed its claim, in UTC from the database clock. The holder refreshes it with the turn heartbeat, so a claim more than 30 seconds old belongs to a node that died and may be taken over.
    "OriginId" smallint,
    -- What started the conversation: 1 a person in the Ask Jooby window, 2 the case narrative job, 3 the case triage job, 4 an agent step of a process, 5 a model benchmark run. Null on rows from before it was recorded and treated as 1. Only conversations a person started are listed in that person's Ask Jooby history; the others are found through the conversation search in Administration.
    CONSTRAINT "PK_AskJoobyConversation" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyConversation_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AskJoobyConversation" IS 'One Ask Jooby conversation, owned by a tenant and a user. The messages are in AskJoobyMessage.';
```

## AskJoobyConversation indexes

```sql
CREATE INDEX "IX_AskJoobyConversation_Owner_Activity" ON "AskJoobyConversation" USING btree ("TenantRegistryId", (lower("CreatedUser")), (COALESCE("UpdatedDate", "CreatedDate", 'epoch'::timestamp)) DESC, "Id" DESC) WHERE ("Deleted" = 0 OR "Deleted" IS NULL) AND ("OriginId" IS NULL OR "OriginId" = 1);
CREATE INDEX "IX_AskJoobyConversation_TenantRegistryId" ON "AskJoobyConversation" USING btree ("TenantRegistryId");
CREATE INDEX "IX_AskJoobyConversation_Tenant_Id" ON "AskJoobyConversation" USING btree ("TenantRegistryId", "Id" DESC);
CREATE INDEX "IX_AskJoobyConversation_Title_Tsv" ON "AskJoobyConversation" USING gin ((to_tsvector('english', COALESCE("Title", ''))));
```

## AskJoobyConversation relationships

The AskJoobyConversation table joins to these tables:

```text
"AskJoobyConversation"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the AskJoobyConversation table:

```text
"AskJoobyAgentGuardRejection"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one, "AskJoobyAgentGuardRejection" not readable by dynamic SQL)
"AskJoobyBenchmarkAskResult"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one, "AskJoobyBenchmarkAskResult" not readable by dynamic SQL)
"AskJoobyCompaction"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyDataCache"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyFile"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyMemory"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyMessage"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyRouting"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one)
"AskJoobyRun"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobySeedProvenance"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to one, "AskJoobySeedProvenance" not readable by dynamic SQL)
"AskJoobyTurnCommand"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to one, "AskJoobyTurnCommand" not readable by dynamic SQL)
"AskJoobyWorkflowStep"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one)
"CaseAgentRun"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one, "CaseAgentRun" not readable by dynamic SQL)
"CaseNote"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one)
"DynamicSqlQueryLog"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
```

The diagram of the AskJoobyConversation table shows it with 8 of the 16 tables it is directly related to, those joined by a declared foreign key first and then in name order. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyCompaction {
        int AskJoobyConversationId FK
    }
    AskJoobyConversation {
        int Id PK
    }
    AskJoobyDataCache {
        int AskJoobyConversationId FK
    }
    AskJoobyFile {
        int AskJoobyConversationId FK
    }
    AskJoobyMemory {
        int AskJoobyConversationId FK
    }
    AskJoobyMessage {
        int AskJoobyConversationId FK
    }
    AskJoobyRun {
        int AskJoobyConversationId FK
    }
    AskJoobyTurnCommand["AskJoobyTurnCommand (not readable by dynamic SQL)"] {
        int AskJoobyConversationId FK
    }
    DynamicSqlQueryLog {
        int AskJoobyConversationId FK
    }
    AskJoobyCompaction }o--o| AskJoobyConversation : "AskJoobyConversationId = Id, declared"
    AskJoobyDataCache }o--o| AskJoobyConversation : "AskJoobyConversationId = Id, declared"
    AskJoobyFile }o--o| AskJoobyConversation : "AskJoobyConversationId = Id, declared"
    AskJoobyMemory }o--o| AskJoobyConversation : "AskJoobyConversationId = Id, declared"
    AskJoobyMessage }o--o| AskJoobyConversation : "AskJoobyConversationId = Id, declared"
    AskJoobyRun }o--o| AskJoobyConversation : "AskJoobyConversationId = Id, declared"
    AskJoobyTurnCommand }o--|| AskJoobyConversation : "AskJoobyConversationId = Id, declared, not readable by dynamic SQL"
    DynamicSqlQueryLog }o--o| AskJoobyConversation : "AskJoobyConversationId = Id, declared"
```

The diagram does not draw the other 8 related tables of the AskJoobyConversation table. Every one of them is in the join lists above.

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "AskJoobyTurnCommand". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyConversation code

The AskJoobyConversation table is mapped by the class `Jube.Data.Poco.AskJoobyConversation` in `Jube.Data/Poco/AskJoobyConversation.cs`.
