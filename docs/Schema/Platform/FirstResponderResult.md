---
layout: default
title: FirstResponderResult
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# FirstResponderResult

One check that matched in a first responder run: the value it reduced to, the threshold it was compared with and the subject it was about. Checks that did not match are not written.

The FirstResponderResult table is in the Platform area of the database schema and has 17 columns.

Dynamic SQL may not read the FirstResponderResult table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## FirstResponderResult columns

```sql
CREATE TABLE "FirstResponderResult" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "FirstResponderInstanceId" bigint NOT NULL,
    -- The run, matching FirstResponderInstance.Id.
    "CheckKey" character varying(200) NOT NULL,
    -- The stable key of the check in the code catalogue, for example Runtime.ThreadPoolQueueLength.
    "FamilyId" smallint NOT NULL,
    -- Enumeration (FirstResponderFamily): 1 Runtime, 2 Engine, 3 Engine nodes, 4 Http, 5 Background jobs, 6 Queues, 7 Postgres, 8 Resp, 9 Proxy and network, 10 Etcd and Patroni, 11 Docker, 12 Archiver and case creation, 13 Logs, 14 Security, 15 Process, 16 Ask Jooby, 17 Baseline.
    "SeverityId" smallint NOT NULL,
    -- Enumeration (FirstResponderSeverity): 1 Alert, 2 Note.
    "Subject" character varying(500),
    -- What the value is about: a node, a model, a queue, a job, a server or a container. Empty when the check is about the platform as a whole.
    "Value" double precision NOT NULL,
    -- The single continuous value the check reduced to over the window.
    "Threshold" double precision NOT NULL,
    -- The threshold the value was compared with.
    "ComparisonId" smallint NOT NULL,
    -- Enumeration (FirstResponderComparison): 1 Above, the check matches when the value is greater than the threshold; 2 Below, when it is less; 3 At or above; 4 At or below.
    "ThresholdSourceId" smallint NOT NULL,
    -- Enumeration (FirstResponderThresholdSource): 1 Default, the threshold in the code catalogue; 2 Override, a threshold set by a landlord.
    "Unit" character varying(50),
    -- The unit of the value and the threshold, for example count, percent, seconds or milliseconds.
    "SampleCount" bigint DEFAULT (0) NOT NULL,
    -- How many stored samples the value was reduced from.
    "BaselineMean" double precision,
    -- For a baseline check, the mean of the retained history before the window.
    "BaselineStandardDeviation" double precision,
    -- For a baseline check, the standard deviation of the retained history before the window.
    "ContrastValue" double precision,
    -- The value the same check reduced to for the same subject over the contrast window. Empty when there was nothing to evaluate there.
    "ContrastMatched" smallint,
    -- 1 when the contrast value also crossed the threshold, so the match is ongoing; 0 when it did not, so the match is new; empty when there is no contrast value.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the result was written.
    CONSTRAINT "PK_FirstResponderResult" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_FirstResponderResult_FirstResponderInstance" FOREIGN KEY ("FirstResponderInstanceId") REFERENCES "FirstResponderInstance" ("Id")
);
COMMENT ON TABLE "FirstResponderResult" IS 'One check that matched in a first responder run: the value it reduced to, the threshold it was compared with and the subject it was about. Checks that did not match are not written.';
```

## FirstResponderResult indexes

```sql
CREATE INDEX "IX_FirstResponderResult_CreatedDate" ON "FirstResponderResult" USING btree ("CreatedDate");
CREATE INDEX "IX_FirstResponderResult_FirstResponderInstanceId" ON "FirstResponderResult" USING btree ("FirstResponderInstanceId", "SeverityId");
```

## FirstResponderResult relationships

The FirstResponderResult table joins to these tables:

```text
"FirstResponderResult"."FirstResponderInstanceId" = "FirstResponderInstance"."Id" (declared, many to one, "FirstResponderResult" not readable by dynamic SQL, "FirstResponderInstance" not readable by dynamic SQL)
```

The diagram of the FirstResponderResult table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    FirstResponderInstance["FirstResponderInstance (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    FirstResponderResult["FirstResponderResult (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint FirstResponderInstanceId FK
    }
    FirstResponderResult }o--|| FirstResponderInstance : "FirstResponderInstanceId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "FirstResponderInstance", "FirstResponderResult". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## FirstResponderResult code

The FirstResponderResult table is mapped by the class `Jube.Data.Poco.FirstResponderResult` in `Jube.Data/Poco/FirstResponderResult.cs`.
