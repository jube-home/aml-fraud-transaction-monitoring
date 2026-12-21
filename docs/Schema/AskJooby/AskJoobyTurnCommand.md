---
layout: default
title: AskJoobyTurnCommand
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyTurnCommand

An instruction for a turn that is running, left in the database so it reaches the node that is running the turn whichever node received it. A stop or a steer typed in the chat, or issued from the Ask Jooby conversations page, is written here; the node running the turn polls for its conversation every couple of seconds (and is woken at once over the service change bus where that is available), consumes each row exactly once and acts on it. Chat is not routed with affinity, so this table, not process memory, is the source of truth.

The AskJoobyTurnCommand table is in the Ask Jooby area of the database schema and has 12 columns.

Dynamic SQL may not read the AskJoobyTurnCommand table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## AskJoobyTurnCommand columns

```sql
CREATE TABLE "AskJoobyTurnCommand" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer,
    "AskJoobyConversationId" integer NOT NULL,
    -- The conversation whose running turn the command is for. Always known, even before the turn's first run row exists.
    "AskJoobyRunId" integer,
    -- The top level run the command was aimed at, where the issuer knew it. A command aimed at a run that is no longer the running turn is consumed and ignored.
    "KindId" smallint NOT NULL,
    -- 1 Stop: finish the turn now from the evidence so far, and a second Stop forces it. 2 Steer: pass Text to the turn's next model call as guidance from the caller.
    "Text" character varying(4000),
    -- For a steer, the guidance wording that is injected, which for an administrator steering someone else's turn starts by saying it is guidance from an administrator. Null for a stop.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    -- The user who issued the command.
    "ConsumedDate" timestamp without time zone,
    -- When a node took the command and acted on it, in UTC. Null until then. The update that sets it is conditional on it still being null, which is what makes a command act exactly once even when two nodes are looking at it.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 always. The column exists for conformity with the rest of the schema; commands are never deleted.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" character varying(255),
    CONSTRAINT "PK_AskJoobyTurnCommand" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyTurnCommand_AskJoobyConversationId_AskJoobyConversat" FOREIGN KEY ("AskJoobyConversationId") REFERENCES "AskJoobyConversation" ("Id"),
    CONSTRAINT "FK_AskJoobyTurnCommand_AskJoobyRunId_AskJoobyRun_Id" FOREIGN KEY ("AskJoobyRunId") REFERENCES "AskJoobyRun" ("Id")
);
COMMENT ON TABLE "AskJoobyTurnCommand" IS 'An instruction for a turn that is running, left in the database so it reaches the node that is running the turn whichever node received it. A stop or a steer typed in the chat, or issued from the Ask Jooby conversations page, is written here; the node running the turn polls for its conversation every couple of seconds (and is woken at once over the service change bus where that is available), consumes each row exactly once and acts on it. Chat is not routed with affinity, so this table, not process memory, is the source of truth.';
```

## AskJoobyTurnCommand indexes

```sql
CREATE INDEX "IX_AskJoobyTurnCommand_AskJoobyConversationId" ON "AskJoobyTurnCommand" USING btree ("AskJoobyConversationId");
CREATE INDEX "IX_AskJoobyTurnCommand_AskJoobyRunId" ON "AskJoobyTurnCommand" USING btree ("AskJoobyRunId");
CREATE INDEX "IX_AskJoobyTurnCommand_Pending" ON "AskJoobyTurnCommand" USING btree ("AskJoobyConversationId", "Id") WHERE "ConsumedDate" IS NULL;
```

## AskJoobyTurnCommand relationships

The AskJoobyTurnCommand table joins to these tables:

```text
"AskJoobyTurnCommand"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to one, "AskJoobyTurnCommand" not readable by dynamic SQL)
"AskJoobyTurnCommand"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one, "AskJoobyTurnCommand" not readable by dynamic SQL)
"AskJoobyTurnCommand"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "AskJoobyTurnCommand" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AskJoobyTurnCommand table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyConversation {
        int Id PK
    }
    AskJoobyRun {
        int Id PK
    }
    AskJoobyTurnCommand["AskJoobyTurnCommand (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
        int AskJoobyConversationId FK
        int AskJoobyRunId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyTurnCommand }o--|| AskJoobyConversation : "AskJoobyConversationId = Id, declared, not readable by dynamic SQL"
    AskJoobyTurnCommand }o--o| AskJoobyRun : "AskJoobyRunId = Id, declared, not readable by dynamic SQL"
    AskJoobyTurnCommand }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "AskJoobyTurnCommand", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyTurnCommand code

The AskJoobyTurnCommand table is mapped by the class `Jube.Data.Poco.AskJoobyTurnCommand` in `Jube.Data/Poco/AskJoobyTurnCommand.cs`.
