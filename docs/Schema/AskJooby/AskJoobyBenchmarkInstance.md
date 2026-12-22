---
layout: default
title: AskJoobyBenchmarkInstance
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyBenchmarkInstance

One queued, running or finished compatibility check or benchmark run of a model profile. Platform wide, for the landlord; the run uses the demonstration tenant and changes nothing in the live platform. The profile values are copied onto the row so a later edit of the profile does not rewrite history.

The AskJoobyBenchmarkInstance table is in the Ask Jooby area of the database schema and has 48 columns.

Dynamic SQL may not read the AskJoobyBenchmarkInstance table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## AskJoobyBenchmarkInstance columns

AskJoobyBenchmarkInstance: columns 1 to 24 of 48.

```sql
CREATE TABLE "AskJoobyBenchmarkInstance" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The public identity of the run.
    "AskJoobyModelProfileId" integer NOT NULL,
    -- The profile run, matching AskJoobyModelProfile.Id.
    "KindId" smallint NOT NULL,
    -- Enumeration (AskJoobyBenchmarkKind): 1 Compatibility, 2 Benchmark, 3 Load sweep.
    "StatusId" smallint NOT NULL,
    -- Enumeration (AskJoobyBenchmarkStatus): 1 Pending, 2 Running, 3 Succeeded, 4 Failed, 5 Cancelled.
    "CancelRequested" smallint,
    -- 1 when the user has asked the run to stop.
    "StopCauseId" smallint,
    -- Enumeration (AskJoobyBenchmarkStopCause): 1 Completed, 2 BudgetExhausted, 3 Cancelled, 4 EndpointUnavailable, 5 Stale, 6 Shutdown, 7 Failed. Null until the run ends.
    "ErrorCodeId" smallint,
    -- Enumeration (AskJoobyBenchmarkError): 1 EndpointUnavailable, 2 Unauthorised, 3 HostBlocked, 4 ResolvesToBlockedAddress, 5 HostNotResolved, 6 RedirectRefused, 7 KeyUnreadable, 8 DemonstrationDataMissing, 9 StarterNotInDemonstrationTenant, 10 ProfileDeleted, 11 Stale, 12 Unexpected, 13 BuildChanged. Never text from a provider or the database.
    "Model" character varying(200) NOT NULL,
    -- The model name, copied from the profile when the run was asked for.
    "EndpointHost" character varying(255) NOT NULL,
    -- The host of the endpoint, copied from the profile; no path and no query.
    "ThinkingDialectId" smallint DEFAULT (1) NOT NULL,
    -- Enumeration (ThinkingDialect), copied from the profile: 1 DeepSeek, 2 None, 3 ReasoningEffort, 4 OpenRouterReasoning, 5 EnableThinkingFlag, 6 ChatTemplateKwargs.
    "EnableThinking" smallint DEFAULT (0) NOT NULL,
    -- 1 when the run asked the model to reason, copied from the profile.
    "ThinkingEffort" smallint DEFAULT (1) NOT NULL,
    -- The reasoning effort, copied from the profile.
    "Temperature" double precision,
    -- The sampling temperature, copied from the profile.
    "MaxOutputTokens" integer,
    -- The most tokens one reply may hold, copied from the profile.
    "Repeats" smallint DEFAULT (1) NOT NULL,
    -- How many times each ask is run, from 1 up to the platform limit.
    "AreaIds" character varying(200),
    -- Comma separated capability area ids (AskJoobyCapabilityArea) the run is limited to. NULL runs every area.
    "AskIds" character varying(2000),
    -- Comma separated ask ids the run is limited to. NULL runs every ask.
    "MaxAsks" integer NOT NULL,
    -- The most asks, counting repeats, the run was allowed to execute.
    "MaxTokens" bigint NOT NULL,
    -- The most tokens the run was allowed to spend.
    "AsksTotal" integer DEFAULT (0) NOT NULL,
    -- How many asks the run set out to execute.
    "AsksDone" integer DEFAULT (0) NOT NULL,
    -- How many asks have been executed.
    "AsksPassed" integer DEFAULT (0) NOT NULL,
    -- How many executed asks passed.
    "AsksErrored" integer DEFAULT (0) NOT NULL
    -- How many asks ended in a provider error and so are not data.
);
COMMENT ON TABLE "AskJoobyBenchmarkInstance" IS 'One queued, running or finished compatibility check or benchmark run of a model profile. Platform wide, for the landlord; the run uses the demonstration tenant and changes nothing in the live platform. The profile values are copied onto the row so a later edit of the profile does not rewrite history.';
```

AskJoobyBenchmarkInstance: columns 25 to 48 of 48.

```sql
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "ProbesTotal" integer DEFAULT (0) NOT NULL;
-- How many compatibility probes the run set out to execute.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "ProbesPassed" integer DEFAULT (0) NOT NULL;
-- How many probes passed.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "ProbesWarned" integer DEFAULT (0) NOT NULL;
-- How many probes ended with a warning.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "ProbesFailed" integer DEFAULT (0) NOT NULL;
-- How many probes failed.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "InputTokens" bigint DEFAULT (0) NOT NULL;
-- The input tokens the run has spent.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "OutputTokens" bigint DEFAULT (0) NOT NULL;
-- The output tokens the run has spent.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "CorpusHash" character varying(64);
-- SHA-256 of the golden ask corpus the run used, so runs on the same corpus can be compared.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "RagBuild" character varying(40);
-- The documentation corpus build the run was measured against.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "SettingsStamp" character varying(100);
-- The stamp of the Ask Jooby settings snapshot the run used.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "Progress" double precision DEFAULT (0) NOT NULL;
-- The share of the run completed, from 0 to 1.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "EgressConfirmedUser" character varying(450) NOT NULL;
-- The landlord user who confirmed that prompts and demonstration data may be sent to the endpoint.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "EgressConfirmedDate" timestamp without time zone NOT NULL;
-- UTC. When that confirmation was made.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "CreatedUser" character varying(450) NOT NULL;
-- The landlord user who asked for the run.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "CreatedDate" timestamp without time zone NOT NULL;
-- UTC. When the run was asked for.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "StartedDate" timestamp without time zone;
-- UTC. When a node began the run. Null while it is pending.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "CompletedDate" timestamp without time zone;
-- UTC. When the run ended. Null until then.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "HeartbeatDate" timestamp without time zone;
-- UTC. The last time the node running it reported progress; a running row whose heartbeat is old is failed as stale.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "ClaimedBy" character varying(450);
-- The node that claimed the run.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "Deleted" smallint DEFAULT (0) NOT NULL;
-- 1 when the run has been logically deleted, otherwise 0.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "DeletedDate" timestamp without time zone;
-- UTC. When the run was logically deleted.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "DeletedUser" character varying(450);
-- The user who logically deleted the run.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "PlanningCallThinking" smallint DEFAULT (0) NOT NULL;
-- 1 when only the first model call of the run, the one that writes the plan, was asked to reason, copied from the profile.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "LoadMaxConcurrency" smallint DEFAULT (0) NOT NULL;
-- The most requests a load sweep holds in flight at once. 0 for every other kind of run.
ALTER TABLE "AskJoobyBenchmarkInstance" ADD COLUMN "LoadPromptTokens" integer DEFAULT (0) NOT NULL;
-- The approximate prompt size, in tokens, of each request of a load sweep. 0 for every other kind of run.
```

AskJoobyBenchmarkInstance: constraints.

```sql
ALTER TABLE "AskJoobyBenchmarkInstance" ADD CONSTRAINT "PK_AskJoobyBenchmarkInstance" PRIMARY KEY ("Id");
ALTER TABLE "AskJoobyBenchmarkInstance" ADD CONSTRAINT "FK_AskJoobyBenchmarkInstance_AskJoobyModelProfile" FOREIGN KEY ("AskJoobyModelProfileId") REFERENCES "AskJoobyModelProfile" ("Id");
```

## AskJoobyBenchmarkInstance indexes

```sql
CREATE INDEX "IX_AskJoobyBenchmarkInstance_AskJoobyModelProfileId" ON "AskJoobyBenchmarkInstance" USING btree ("AskJoobyModelProfileId");
CREATE INDEX "IX_AskJoobyBenchmarkInstance_CreatedDate" ON "AskJoobyBenchmarkInstance" USING btree ("CreatedDate");
CREATE UNIQUE INDEX "IX_AskJoobyBenchmarkInstance_Guid" ON "AskJoobyBenchmarkInstance" USING btree ("Guid");
CREATE INDEX "IX_AskJoobyBenchmarkInstance_StatusId_CreatedDate" ON "AskJoobyBenchmarkInstance" USING btree ("StatusId", "CreatedDate");
```

## AskJoobyBenchmarkInstance relationships

The AskJoobyBenchmarkInstance table joins to these tables:

```text
"AskJoobyBenchmarkInstance"."AskJoobyModelProfileId" = "AskJoobyModelProfile"."Id" (declared, many to one, "AskJoobyBenchmarkInstance" not readable by dynamic SQL, "AskJoobyModelProfile" not readable by dynamic SQL)
```

These tables join to the AskJoobyBenchmarkInstance table:

```text
"AskJoobyBenchmarkAskResult"."AskJoobyBenchmarkInstanceId" = "AskJoobyBenchmarkInstance"."Id" (declared, many to one, "AskJoobyBenchmarkAskResult" not readable by dynamic SQL, "AskJoobyBenchmarkInstance" not readable by dynamic SQL)
"AskJoobyBenchmarkLoadResult"."AskJoobyBenchmarkInstanceId" = "AskJoobyBenchmarkInstance"."Id" (declared, many to one, "AskJoobyBenchmarkLoadResult" not readable by dynamic SQL, "AskJoobyBenchmarkInstance" not readable by dynamic SQL)
"AskJoobyBenchmarkProbeResult"."AskJoobyBenchmarkInstanceId" = "AskJoobyBenchmarkInstance"."Id" (declared, many to one, "AskJoobyBenchmarkProbeResult" not readable by dynamic SQL, "AskJoobyBenchmarkInstance" not readable by dynamic SQL)
```

The diagram of the AskJoobyBenchmarkInstance table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyBenchmarkAskResult["AskJoobyBenchmarkAskResult (not readable by dynamic SQL)"] {
        bigint AskJoobyBenchmarkInstanceId FK
    }
    AskJoobyBenchmarkInstance["AskJoobyBenchmarkInstance (not readable by dynamic SQL)"] {
        bigint Id PK
        int AskJoobyModelProfileId FK
    }
    AskJoobyBenchmarkLoadResult["AskJoobyBenchmarkLoadResult (not readable by dynamic SQL)"] {
        bigint AskJoobyBenchmarkInstanceId FK
    }
    AskJoobyBenchmarkProbeResult["AskJoobyBenchmarkProbeResult (not readable by dynamic SQL)"] {
        bigint AskJoobyBenchmarkInstanceId FK
    }
    AskJoobyModelProfile["AskJoobyModelProfile (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyBenchmarkAskResult }o--|| AskJoobyBenchmarkInstance : "AskJoobyBenchmarkInstanceId = Id, declared, not readable by dynamic SQL"
    AskJoobyBenchmarkInstance }o--|| AskJoobyModelProfile : "AskJoobyModelProfileId = Id, declared, not readable by dynamic SQL"
    AskJoobyBenchmarkLoadResult }o--|| AskJoobyBenchmarkInstance : "AskJoobyBenchmarkInstanceId = Id, declared, not readable by dynamic SQL"
    AskJoobyBenchmarkProbeResult }o--|| AskJoobyBenchmarkInstance : "AskJoobyBenchmarkInstanceId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "AskJoobyBenchmarkAskResult", "AskJoobyBenchmarkInstance", "AskJoobyBenchmarkLoadResult", "AskJoobyBenchmarkProbeResult", "AskJoobyModelProfile". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyBenchmarkInstance code

The AskJoobyBenchmarkInstance table is mapped by the class `Jube.Data.Poco.AskJoobyBenchmarkInstance` in `Jube.Data/Poco/AskJoobyBenchmarkInstance.cs`.
