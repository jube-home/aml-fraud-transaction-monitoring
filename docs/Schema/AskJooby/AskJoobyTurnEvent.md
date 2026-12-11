---
layout: default
title: AskJoobyTurnEvent
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyTurnEvent

The append only timeline of things that happened to a turn rather than inside it: a person stopped it, a person steered it, it was wrapped up from evidence. One row per event, on the top level run of the turn, in the order they happened. The path view and the health badges of the Ask Jooby conversations page read it, so a stop or a steer can be seen in the order it landed among the tool calls. Nothing is ever deleted.

The AskJoobyTurnEvent table is in the Ask Jooby area of the database schema and has 10 columns.

Dynamic SQL may not read the AskJoobyTurnEvent table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## AskJoobyTurnEvent columns

```sql
CREATE TABLE "AskJoobyTurnEvent" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer,
    "AskJoobyRunId" integer NOT NULL,
    -- The top level run of the turn the event belongs to.
    "KindId" smallint NOT NULL,
    -- What happened. 1 PlanWritten, 2 PlanUpdated, 3 Anchored, 4 SoftSteer (the turn was told once it was close to a limit), 5 DriftDetected (the drift detector saw a signal that the turn had moved away from the request), 6 DriftSteer (the turn was reminded of the request and the step it was on), 7 WrapUp, 8 UserStop, 9 UserSteer, 10 Replan, 11 Refusal, 12 Resume (this turn was started by the Continue action and picked up the plan and evidence digest of an earlier turn that ended early), 13 UserFlag (the person who asked flagged the answer as not what they asked), 14 CompactionFailed, 15 Compacted, 16 OnTaskVerdict (the validation pass judged whether the answer addressed the request: yes, partial or no, with the plan steps it found unaddressed when a plan existed). Kinds are reserved for the turn management slices that raise them; a kind no slice has built yet does not appear. 14 and 15 are raised after the turn has ended, when the conversation grew long enough to be summarised: 15 says it was summarised and how many messages were kept word for word, 14 says the attempt failed or timed out and the conversation was left as it was. 5 and 6 carry the signals that fired: OffPlanSpawns, PlanStalled, NoNewEvidence and NoPlan. 13 is raised after the turn has ended, when the person flags the answer.
    "DetailJson" text,
    -- A small JSON object describing the event, such as who asked for a stop and whether it was graceful or forced, or which limit a wrap up answered. It never holds customer data or the text of a steer, which is in the conversation transcript.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    -- The user the event is attributed to: the person who stopped or steered, or the user the turn ran for when the system raised it.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 always. The column exists for conformity with the rest of the schema; events are never deleted.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" character varying(255),
    CONSTRAINT "PK_AskJoobyTurnEvent" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyTurnEvent_AskJoobyRunId_AskJoobyRun_Id" FOREIGN KEY ("AskJoobyRunId") REFERENCES "AskJoobyRun" ("Id")
);
COMMENT ON TABLE "AskJoobyTurnEvent" IS 'The append only timeline of things that happened to a turn rather than inside it: a person stopped it, a person steered it, it was wrapped up from evidence. One row per event, on the top level run of the turn, in the order they happened. The path view and the health badges of the Ask Jooby conversations page read it, so a stop or a steer can be seen in the order it landed among the tool calls. Nothing is ever deleted.';
```

## AskJoobyTurnEvent indexes

```sql
CREATE INDEX "IX_AskJoobyTurnEvent_AskJoobyRunId" ON "AskJoobyTurnEvent" USING btree ("AskJoobyRunId", "Id");
```

## AskJoobyTurnEvent relationships

The AskJoobyTurnEvent table joins to these tables:

```text
"AskJoobyTurnEvent"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to one, "AskJoobyTurnEvent" not readable by dynamic SQL)
"AskJoobyTurnEvent"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "AskJoobyTurnEvent" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AskJoobyTurnEvent table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyRun {
        int Id PK
    }
    AskJoobyTurnEvent["AskJoobyTurnEvent (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
        int AskJoobyRunId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyTurnEvent }o--|| AskJoobyRun : "AskJoobyRunId = Id, declared, not readable by dynamic SQL"
    AskJoobyTurnEvent }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "AskJoobyTurnEvent", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyTurnEvent code

The AskJoobyTurnEvent table is mapped by the class `Jube.Data.Poco.AskJoobyTurnEvent` in `Jube.Data/Poco/AskJoobyTurnEvent.cs`.
