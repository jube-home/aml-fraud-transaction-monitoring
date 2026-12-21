---
layout: default
title: AskJoobyBenchmarkLoadResult
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyBenchmarkLoadResult

One concurrency level of a load sweep: how long requests of one size took and how much the endpoint produced while that many were in flight.

The AskJoobyBenchmarkLoadResult table is in the Ask Jooby area of the database schema and has 14 columns.

Dynamic SQL may not read the AskJoobyBenchmarkLoadResult table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## AskJoobyBenchmarkLoadResult columns

```sql
CREATE TABLE "AskJoobyBenchmarkLoadResult" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyBenchmarkInstanceId" bigint NOT NULL,
    -- The run, matching AskJoobyBenchmarkInstance.Id.
    "Concurrency" smallint NOT NULL,
    -- The number of requests held in flight at once for this level.
    "Requests" integer NOT NULL,
    -- The requests sent at this level.
    "Errored" integer NOT NULL,
    -- The requests that failed or timed out. They are left out of every timing.
    "FirstTokenP50Ms" bigint NOT NULL,
    -- The median time from sending a request to the first token of the reply, in milliseconds.
    "FirstTokenP95Ms" bigint NOT NULL,
    -- The 95th percentile time to the first token, in milliseconds.
    "DurationP50Ms" bigint NOT NULL,
    -- The median time from sending a request to the end of the reply, in milliseconds.
    "DurationP95Ms" bigint NOT NULL,
    -- The 95th percentile time to the end of the reply, in milliseconds.
    "OutputTokensPerSecond" double precision NOT NULL,
    -- Output tokens of every request of the level divided by the wall time of the level.
    "InputTokens" bigint NOT NULL,
    -- The input tokens the endpoint reported for the level.
    "OutputTokens" bigint NOT NULL,
    -- The output tokens the endpoint reported for the level.
    "DurationMs" bigint NOT NULL,
    -- The wall time of the level, in milliseconds.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the level finished.
    CONSTRAINT "PK_AskJoobyBenchmarkLoadResult" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyBenchmarkLoadResult_AskJoobyBenchmarkInstance" FOREIGN KEY ("AskJoobyBenchmarkInstanceId") REFERENCES "AskJoobyBenchmarkInstance" ("Id")
);
COMMENT ON TABLE "AskJoobyBenchmarkLoadResult" IS 'One concurrency level of a load sweep: how long requests of one size took and how much the endpoint produced while that many were in flight.';
```

## AskJoobyBenchmarkLoadResult indexes

```sql
CREATE INDEX "IX_AskJoobyBenchmarkLoadResult_InstanceId_Concurrency" ON "AskJoobyBenchmarkLoadResult" USING btree ("AskJoobyBenchmarkInstanceId", "Concurrency");
```

## AskJoobyBenchmarkLoadResult relationships

The AskJoobyBenchmarkLoadResult table joins to these tables:

```text
"AskJoobyBenchmarkLoadResult"."AskJoobyBenchmarkInstanceId" = "AskJoobyBenchmarkInstance"."Id" (declared, many to one, "AskJoobyBenchmarkLoadResult" not readable by dynamic SQL, "AskJoobyBenchmarkInstance" not readable by dynamic SQL)
```

The diagram of the AskJoobyBenchmarkLoadResult table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyBenchmarkInstance["AskJoobyBenchmarkInstance (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    AskJoobyBenchmarkLoadResult["AskJoobyBenchmarkLoadResult (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint AskJoobyBenchmarkInstanceId FK
    }
    AskJoobyBenchmarkLoadResult }o--|| AskJoobyBenchmarkInstance : "AskJoobyBenchmarkInstanceId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "AskJoobyBenchmarkInstance", "AskJoobyBenchmarkLoadResult". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyBenchmarkLoadResult code

The AskJoobyBenchmarkLoadResult table is mapped by the class `Jube.Data.Poco.AskJoobyBenchmarkLoadResult` in `Jube.Data/Poco/AskJoobyBenchmarkLoadResult.cs`.
