---
layout: default
title: AskJoobyBenchmarkProbeResult
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyBenchmarkProbeResult

One compatibility probe of a check run: what it observed against the candidate model and whether it passed, warned or failed. The hint shown for the outcome is held in resources, not in this table.

The AskJoobyBenchmarkProbeResult table is in the Ask Jooby area of the database schema and has 13 columns.

Dynamic SQL may not read the AskJoobyBenchmarkProbeResult table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## AskJoobyBenchmarkProbeResult columns

```sql
CREATE TABLE "AskJoobyBenchmarkProbeResult" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyBenchmarkInstanceId" bigint NOT NULL,
    -- The run, matching AskJoobyBenchmarkInstance.Id.
    "ProbeId" smallint NOT NULL,
    -- Enumeration (AskJoobyCompatibilityProbe): 1 EndpointReachable, 2 Streaming, 3 ToolCallValidJson, 4 ToolCallStreaming, 5 MultipleToolCalls, 6 ToolResultRoundTrip, 7 DataPointerEcho, 8 ThinkingOff, 9 ThinkingOn, 10 ReasoningLocation, 11 ToolMarkupLeak, 12 JsonMode, 13 ValidatorFormat, 14 TopicBoundaryFormat, 15 UtilityFormats, 16 ContextWindow, 17 TemperatureZero, 18 MaxOutputTokens, 19 ChatPresentation.
    "OutcomeId" smallint NOT NULL,
    -- Enumeration (AskJoobyProbeOutcome): 1 Passed, 2 Warning, 3 Failed, 4 Skipped, 5 Errored.
    "Blocking" smallint DEFAULT (0) NOT NULL,
    -- 1 when a failure of the probe stops the model running the main chat role.
    "ObservedId" smallint,
    -- A probe specific enumeration value that was observed, such as the dialect that silenced reasoning, the field reasoning arrived in or the markup form that leaked.
    "ObservedValue" double precision,
    -- A probe specific number that was observed, such as tokens or a share.
    "HttpStatus" integer,
    -- The HTTP status the endpoint answered with when the probe failed on a response. Never a body.
    "Sample" text,
    -- The model output, bounded to 8,000 characters, kept only for the presentation and format probes.
    "InputTokens" bigint DEFAULT (0) NOT NULL,
    -- The input tokens the probe spent.
    "OutputTokens" bigint DEFAULT (0) NOT NULL,
    -- The output tokens the probe spent.
    "DurationMs" bigint DEFAULT (0) NOT NULL,
    -- How long the probe took, in milliseconds.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the probe finished.
    CONSTRAINT "PK_AskJoobyBenchmarkProbeResult" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyBenchmarkProbeResult_AskJoobyBenchmarkInstance" FOREIGN KEY ("AskJoobyBenchmarkInstanceId") REFERENCES "AskJoobyBenchmarkInstance" ("Id")
);
COMMENT ON TABLE "AskJoobyBenchmarkProbeResult" IS 'One compatibility probe of a check run: what it observed against the candidate model and whether it passed, warned or failed. The hint shown for the outcome is held in resources, not in this table.';
```

## AskJoobyBenchmarkProbeResult indexes

```sql
CREATE INDEX "IX_AskJoobyBenchmarkProbeResult_InstanceId_ProbeId" ON "AskJoobyBenchmarkProbeResult" USING btree ("AskJoobyBenchmarkInstanceId", "ProbeId");
```

## AskJoobyBenchmarkProbeResult relationships

The AskJoobyBenchmarkProbeResult table joins to these tables:

```text
"AskJoobyBenchmarkProbeResult"."AskJoobyBenchmarkInstanceId" = "AskJoobyBenchmarkInstance"."Id" (declared, many to one, "AskJoobyBenchmarkProbeResult" not readable by dynamic SQL, "AskJoobyBenchmarkInstance" not readable by dynamic SQL)
```

The diagram of the AskJoobyBenchmarkProbeResult table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyBenchmarkInstance["AskJoobyBenchmarkInstance (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    AskJoobyBenchmarkProbeResult["AskJoobyBenchmarkProbeResult (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint AskJoobyBenchmarkInstanceId FK
    }
    AskJoobyBenchmarkProbeResult }o--|| AskJoobyBenchmarkInstance : "AskJoobyBenchmarkInstanceId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "AskJoobyBenchmarkInstance", "AskJoobyBenchmarkProbeResult". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyBenchmarkProbeResult code

The AskJoobyBenchmarkProbeResult table is mapped by the class `Jube.Data.Poco.AskJoobyBenchmarkProbeResult` in `Jube.Data/Poco/AskJoobyBenchmarkProbeResult.cs`.
