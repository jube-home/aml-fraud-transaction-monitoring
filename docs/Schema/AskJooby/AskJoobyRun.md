---
layout: default
title: AskJoobyRun
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyRun

One agent run, which is either the top level turn or a specialist spawned by one, linked to its parent by ParentAskJoobyRunId. AgentType says which specialist it was and Depth how far down the spawn tree it sat.

The AskJoobyRun table is in the Ask Jooby area of the database schema and has 30 columns.

Dynamic SQL may read the AskJoobyRun table.

## AskJoobyRun columns

AskJoobyRun: columns 1 to 15 of 30.

```sql
CREATE TABLE "AskJoobyRun" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyConversationId" integer,
    "ParentAskJoobyRunId" integer,
    "TenantRegistryId" integer,
    "AgentType" character varying(255),
    "Depth" integer,
    "Task" text,
    "Result" text,
    "StatusId" smallint,
    "DurationMs" bigint,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    "AskJoobyRoutingId" integer,
    -- The routing decision that produced this run. Set only on the top level run of a turn: a delegated child reaches its route through ParentAskJoobyRunId, and stamping it on every child would say each had been routed, which no child was.
    "StopReasonId" smallint,
    -- Why the turn ended, on the top level run only. 1 Completed, 2 SoftSteer, 3 IterationCap, 4 WallClock, 5 Idle, 6 Budget, 7 SpawnCap, 8 ToolCap, 9 Depth, 10 LoopDetected, 11 HandBackCap, 12 GuardBlock, 13 Error, 14 Cancelled, 15 UserStopped (someone pressed Stop and the turn answered from the evidence it had), 16 Drift (the turn moved away from the request, was reminded of it, did not get back on track within the window and was ended in enforce mode, answering from the evidence it had), 17 Abandoned (the node running the turn stopped heartbeating and the turn was closed by the sweep). Null on delegated runs and on turns recorded before reasons existed.
    "SettingsStamp" character varying(32)
    -- A short fingerprint of the effective Ask Jooby settings, and the highest override version among them, that the turn started with. Only the top level run of a turn carries one. Two turns with the same stamp ran under identical settings, so a change in how turns behave can be compared before and after a setting was edited. Null for turns from before this was recorded.
);
COMMENT ON TABLE "AskJoobyRun" IS 'One agent run, which is either the top level turn or a specialist spawned by one, linked to its parent by ParentAskJoobyRunId. AgentType says which specialist it was and Depth how far down the spawn tree it sat.';
```

AskJoobyRun: columns 16 to 30 of 30.

```sql
ALTER TABLE "AskJoobyRun" ADD COLUMN "LastActivityDate" timestamp without time zone;
-- The heartbeat of a live turn, in UTC from the database clock. The node running the turn writes it about every 10 seconds on the top level run for as long as the turn is alive, so a turn whose heartbeat is more than 30 seconds old belongs to a node that has died and is shown as abandoned. Null on a delegated child run and on turns from before the heartbeat existed, where the creation date stands in for it.
ALTER TABLE "AskJoobyRun" ADD COLUMN "StopRequestedDate" timestamp without time zone;
-- When someone asked for this turn to be stopped, in UTC. Set once, by the first request, on the top level run. The stop itself is carried by a row in AskJoobyTurnCommand that the node running the turn consumes, so this column records that a stop was requested, not that it has taken effect; StopReasonId records how the turn actually ended.
ALTER TABLE "AskJoobyRun" ADD COLUMN "StopRequestedUser" character varying(255);
-- The user who first asked for this turn to be stopped: the person who started it, or an administrator holding the control permission.
ALTER TABLE "AskJoobyRun" ADD COLUMN "HealthFlags" integer;
-- A bitmask of the health badges the turn earned, written when the turn ends and again when something later changes it: 1 RetryLoop, 2 FanOut, 4 Bounce, 8 OffPlan, 16 Drift, 32 WrapUp, 64 GuardBlock, 128 EffortNoOutput, 256 Steered, 512 UserStopped, 1024 AnomalousFinish, 2048 RoutingFallback, 4096 OffAsk (the validation pass judged that the answer only partly addressed the request, or did not address it), 8192 NotWhatIAsked (the person who asked flagged the answer as not what they asked). Only the top level run carries it. Null while the turn is live and for turns from before it was recorded, where the monitor works the badges out from the turn's rows instead.
ALTER TABLE "AskJoobyRun" ADD COLUMN "PlanAlignmentId" smallint;
-- How the specialist this run is served the plan of the turn that sent it out, decided in code at the moment it was started. 0 None, the turn had no plan when it was started or the run was sent out by a specialist rather than by the top level agent. 1 OnPlan, the specialist or its stable matched an open step of the plan. 2 OffPlan, it matched no open step and was sent anyway, after the first attempt was refused once with a request to add a step or answer directly. 3 Repeat, a second specialist of the same kind was asked the same task; a repeat is refused rather than started, so it is counted in the turn events and does not normally appear on a run. Null on runs from before the alignment was recorded, and on the top level run, where the monitor works it out from the plan and the delegations instead.
ALTER TABLE "AskJoobyRun" ADD COLUMN "PlanStepNumber" integer;
-- The number, starting at 1, of the plan step this run was sent out to serve, taken from the plan revision in force when it was started. Null when PlanAlignmentId is not 1 and on the top level run. The plan step moves to in progress when the run starts and to returned, which is done pending the caller's check, when its report comes back.
ALTER TABLE "AskJoobyRun" ADD COLUMN "ResumePlanJson" text;
-- The plan as it stood when a turn ended for any reason other than completing, as JSON: the revision, the reason it was last changed and each step with its number, wording, specialist, stable, check and status (pending, in_progress, done, blocked, skipped or returned). It is what lets the Continue action hand the unfinished plan, with its marks, to the next turn. Only the top level run carries it, and only when the turn ended early and had a plan; null otherwise.
ALTER TABLE "AskJoobyRun" ADD COLUMN "ResumeDigest" text;
-- A short digest of the evidence a turn had gathered when it ended for any reason other than completing: the tool calls that were made and the head of what each returned or why it failed, and the first lines of what each specialist reported. It is built from the record of the turn by code and not written by the model, and it is capped in length. The next turn started by the Continue action receives it so that work already done is not repeated. Only the top level run carries it; null when the turn completed or gathered nothing.
ALTER TABLE "AskJoobyRun" ADD COLUMN "ResumeFromRunId" integer;
-- On the top level run of a turn that was started by the Continue action, the Id of the earlier top level run whose plan and evidence digest it picked up. A run that is named here has been continued, so it is not offered for continuing again. Null on every other run.
ALTER TABLE "AskJoobyRun" ADD COLUMN "HealthLevelId" smallint;
-- How well the turn was going the last time it was graded, on the top level run only: 1 OnTrack, 2 Watching (a limit is more than half used, a drift signal fired, a health badge was earned or the effort was heavy) or 3 OffTrack (a limit is nearly used up, two drift signals fired together, or the turn was ended for moving away from the request). It is graded by code from the facts of the turn, with no model call, each time the turn changes and once more when it ends, so on a finished turn it is the grade at the end. It only informs and never stops or steers a turn. Null on turns from before it was recorded, where the monitor works the grade out from the turn's rows instead.
ALTER TABLE "AskJoobyRun" ADD COLUMN "HealthEffortId" smallint;
-- How proportionate the effort the turn used was the last time it was graded, on the top level run only: 1 Proportionate, 2 Heavy or 3 Extreme. It is judged from documentation searches, tool calls and specialists sent out, calls that repeated an earlier one or brought nothing new, calls made after there was enough evidence to answer, specialists beyond what the plan has steps for, and tokens spent for each piece of evidence, against the thresholds in the Staying on trail settings. A turn can reach the right answer and still be Extreme. Null on turns from before it was recorded.
ALTER TABLE "AskJoobyRun" ADD COLUMN "PeakHealthLevelId" smallint;
-- The worst grade the turn reached at any point while it ran, on the top level run only, using the same values as HealthLevelId. A turn that was Off track and then recovered shows Off track here and On track or Watching in HealthLevelId. Null on turns from before it was recorded.
ALTER TABLE "AskJoobyRun" ADD COLUMN "PeakHealthEffortId" smallint;
-- The heaviest effort grade the turn reached at any point while it ran, on the top level run only, using the same values as HealthEffortId. Null on turns from before it was recorded.
ALTER TABLE "AskJoobyRun" ADD COLUMN "ProcessInstanceId" bigint;
-- The process instance whose agent step started the turn, on the top level run only, so the Ask Jooby conversations page can link back to the process and the process can link to its run. Null when a person asked in the chat, and on turns from before it was recorded. It is the Id of the ProcessInstance row, with no foreign key because a process instance is erased independently of the conversation, which is retained.
ALTER TABLE "AskJoobyRun" ADD COLUMN "PromptAdditionsHash" character varying(16);
-- A short fingerprint of the prompt additions of the tenant that were in force when the turn started, so a change in behaviour can be traced to a change in guidance. Only the top level run of a turn carries one. Null when the tenant had no active additions, and for turns from before this was recorded.
```

AskJoobyRun: constraints.

```sql
ALTER TABLE "AskJoobyRun" ADD CONSTRAINT "PK_AskJoobyRun" PRIMARY KEY ("Id");
ALTER TABLE "AskJoobyRun" ADD CONSTRAINT "FK_AskJoobyRun_AskJoobyConversationId_AskJoobyConversation_Id" FOREIGN KEY ("AskJoobyConversationId") REFERENCES "AskJoobyConversation" ("Id");
ALTER TABLE "AskJoobyRun" ADD CONSTRAINT "FK_AskJoobyRun_ParentAskJoobyRunId_AskJoobyRun_Id" FOREIGN KEY ("ParentAskJoobyRunId") REFERENCES "AskJoobyRun" ("Id");
```

## AskJoobyRun indexes

```sql
CREATE INDEX "IX_AskJoobyRun_AskJoobyConversationId" ON "AskJoobyRun" USING btree ("AskJoobyConversationId");
CREATE INDEX "IX_AskJoobyRun_AskJoobyRoutingId" ON "AskJoobyRun" USING btree ("AskJoobyRoutingId");
CREATE INDEX "IX_AskJoobyRun_CreatedDate" ON "AskJoobyRun" USING btree ("CreatedDate");
CREATE INDEX "IX_AskJoobyRun_ParentAskJoobyRunId" ON "AskJoobyRun" USING btree ("ParentAskJoobyRunId");
CREATE INDEX "IX_AskJoobyRun_ResumeFromRunId" ON "AskJoobyRun" USING btree ("ResumeFromRunId") WHERE "ResumeFromRunId" IS NOT NULL;
CREATE INDEX "IX_AskJoobyRun_Root_LastActivityDate" ON "AskJoobyRun" USING btree ("LastActivityDate") WHERE "ParentAskJoobyRunId" IS NULL AND "StatusId" = 1;
CREATE INDEX "IX_AskJoobyRun_TenantRegistryId" ON "AskJoobyRun" USING btree ("TenantRegistryId");
```

## AskJoobyRun relationships

The AskJoobyRun table joins to these tables:

```text
"AskJoobyRun"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyRun"."AskJoobyRoutingId" = "AskJoobyRouting"."Id" (by name, many to zero or one)
"AskJoobyRun"."ParentAskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
"AskJoobyRun"."ProcessInstanceId" = "ProcessInstance"."Id" (by name, many to zero or one, "ProcessInstance" not readable by dynamic SQL)
"AskJoobyRun"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the AskJoobyRun table:

```text
"AskJoobyEmbeddingCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
"AskJoobyMessage"."AskJoobyRunId" = "AskJoobyRun"."Id" (by name, many to zero or one)
"AskJoobyModelCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
"AskJoobyOpenCorporatesCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
"AskJoobyRerankCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
"AskJoobyToolCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
"AskJoobyTurnCommand"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one, "AskJoobyTurnCommand" not readable by dynamic SQL)
"AskJoobyTurnCost"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, one to zero or one)
"AskJoobyTurnEvent"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to one, "AskJoobyTurnEvent" not readable by dynamic SQL)
"AskJoobyWebSearchCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
```

The diagram of the AskJoobyRun table shows it with 8 of the 14 tables it is directly related to, those joined by a declared foreign key first and then in name order. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyConversation {
        int Id PK
    }
    AskJoobyEmbeddingCall {
        int AskJoobyRunId FK
    }
    AskJoobyModelCall {
        int AskJoobyRunId FK
    }
    AskJoobyOpenCorporatesCall {
        int AskJoobyRunId FK
    }
    AskJoobyRerankCall {
        int AskJoobyRunId FK
    }
    AskJoobyRun {
        int Id PK
        int AskJoobyConversationId FK
        int ParentAskJoobyRunId FK
    }
    AskJoobyToolCall {
        int AskJoobyRunId FK
    }
    AskJoobyTurnCommand["AskJoobyTurnCommand (not readable by dynamic SQL)"] {
        int AskJoobyRunId FK
    }
    AskJoobyTurnCost {
        int AskJoobyRunId FK, UK
    }
    AskJoobyEmbeddingCall }o--o| AskJoobyRun : "AskJoobyRunId = Id, declared"
    AskJoobyModelCall }o--o| AskJoobyRun : "AskJoobyRunId = Id, declared"
    AskJoobyOpenCorporatesCall }o--o| AskJoobyRun : "AskJoobyRunId = Id, declared"
    AskJoobyRerankCall }o--o| AskJoobyRun : "AskJoobyRunId = Id, declared"
    AskJoobyRun }o--o| AskJoobyConversation : "AskJoobyConversationId = Id, declared"
    AskJoobyRun }o--o| AskJoobyRun : "ParentAskJoobyRunId = Id, declared"
    AskJoobyToolCall }o--o| AskJoobyRun : "AskJoobyRunId = Id, declared"
    AskJoobyTurnCommand }o--o| AskJoobyRun : "AskJoobyRunId = Id, declared, not readable by dynamic SQL"
    AskJoobyTurnCost |o--o| AskJoobyRun : "AskJoobyRunId = Id, declared"
```

The diagram does not draw the other 6 related tables of the AskJoobyRun table. Every one of them is in the join lists above.

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "AskJoobyTurnCommand". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyRun code

The AskJoobyRun table is mapped by the class `Jube.Data.Poco.AskJoobyRun` in `Jube.Data/Poco/AskJoobyRun.cs`.
