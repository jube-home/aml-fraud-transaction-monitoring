---
layout: default
title: CaseRiskAssessment
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseRiskAssessment

An immutable record of one computed risk assessment of a Case: how likely it is to be confirmed a true positive, how bad it would be if real, how urgent it is, and the Priority those three produce. A new row is written each time the risk is recomputed and no row is ever changed, so the latest row is what the Cases page shows and the earlier rows are the case risk history. Likelihood, impact and urgency are stored separately and Priority is never meaningful without them.

The CaseRiskAssessment table is in the Cases area of the database schema and has 20 columns.

Dynamic SQL may not read the CaseRiskAssessment table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseRiskAssessment columns

```sql
CREATE TABLE "CaseRiskAssessment" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server-assigned identity of the assessment.
    "CaseId" integer NOT NULL,
    -- The Case assessed; the assessments are removed with the case.
    "Sequence" integer NOT NULL,
    -- One-based position of this assessment in the case's history. The highest sequence for a case is its current assessment.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- When the assessment was computed (UTC).
    "TriggerId" smallint NOT NULL,
    -- What caused the recompute. 1 Initial, 2 Activation attached, 3 Linked key changed, 4 Neighbour tagged, 5 Diary or lane threshold, 6 Payment hold, 7 Finding recorded, 8 Typology changed, 9 Risk model changed, 10 Scheduled sweep, 11 Entity rating changed.
    "MethodId" smallint NOT NULL,
    -- How the likelihood was produced. 1 Cold start (calibrated evidence combination, not yet verified against outcomes), 2 Learned (a trained and promoted combiner).
    "MethodVersion" integer,
    -- Version of the learned combiner that produced the likelihood; null for cold start.
    "BaseRate" double precision,
    -- Share of closed cases in this Case Workflow confirmed true positive, the starting point the evidence moved the likelihood away from; null when the workflow has no closed cases yet.
    "LikelihoodProbability" double precision NOT NULL,
    -- Probability, between 0 and 1, that the case will be confirmed a true positive.
    "LikelihoodBandId" smallint NOT NULL,
    -- Band of the likelihood. 1 Unlikely (below 25 percent), 2 Possible (25 to below 50), 3 Likely (50 to below 75), 4 Very likely (75 percent or more).
    "EvidenceCount" integer DEFAULT (0) NOT NULL,
    -- How many comparable closed cases stand behind the likelihood; zero means the figure is a cold-start estimate that has not been checked against outcomes.
    "ContributionsJson" jsonb,
    -- Every piece of evidence that moved the likelihood, as a list with family, label, source, log-odds contribution after shrinkage and whether it was discounted for sharing inputs. The contributions sum exactly to the log-odds distance from the base rate.
    "ImpactId" smallint NOT NULL,
    -- Severity if the case is real. 1 Minimal, 2 Low, 3 Moderate, 4 High, 5 Severe. Never depends on the likelihood.
    "ImpactComponentsJson" jsonb,
    -- The components that produced the impact: typology severity, money band, exposure uplift and breadth uplift, each with its value and source.
    "LaneId" smallint NOT NULL,
    -- Urgency lane, which orders cases before Priority does. 1 Live money, 2 Mandatory, 3 Deadline near, 4 Standard.
    "LaneReason" text,
    -- Plain statement of why the case is in its lane, for example which diary or rule put it there.
    "NextDeadlineDate" timestamp without time zone,
    -- The next obligation the case must meet (UTC), such as a regulatory diary; null when there is none.
    "DeadlineBreached" smallint DEFAULT (0) NOT NULL,
    -- 1 when the next deadline has already passed, which keeps the case in the Deadline near lane; otherwise 0.
    "ExpectedHarm" double precision NOT NULL,
    -- Likelihood multiplied by the weight of the impact band; the quantity Priority is scaled from.
    "Priority" integer NOT NULL,
    -- Expected harm scaled to 0 to 100 for display and sorting within a lane. Always shown with its likelihood, impact and lane.
    CONSTRAINT "PK_CaseRiskAssessment" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseRiskAssessment_CaseId_Case_Id" FOREIGN KEY ("CaseId") REFERENCES "Case" ("Id") ON DELETE CASCADE
);
COMMENT ON TABLE "CaseRiskAssessment" IS 'An immutable record of one computed risk assessment of a Case: how likely it is to be confirmed a true positive, how bad it would be if real, how urgent it is, and the Priority those three produce. A new row is written each time the risk is recomputed and no row is ever changed, so the latest row is what the Cases page shows and the earlier rows are the case risk history. Likelihood, impact and urgency are stored separately and Priority is never meaningful without them.';
```

## CaseRiskAssessment indexes

```sql
CREATE UNIQUE INDEX "IX_CaseRiskAssessment_CaseId_Sequence_Desc" ON "CaseRiskAssessment" USING btree ("CaseId", "Sequence" DESC);
CREATE INDEX "IX_CaseRiskAssessment_CreatedDate" ON "CaseRiskAssessment" USING btree ("CreatedDate");
```

## CaseRiskAssessment relationships

The CaseRiskAssessment table joins to these tables:

```text
"CaseRiskAssessment"."CaseId" = "Case"."Id" (declared, many to one, "CaseRiskAssessment" not readable by dynamic SQL)
```

The diagram of the CaseRiskAssessment table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseRiskAssessment["CaseRiskAssessment (not readable by dynamic SQL)"] {
        bigint Id PK
        int CaseId FK
    }
    CaseRiskAssessment }o--|| Case : "CaseId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseRiskAssessment". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseRiskAssessment code

The CaseRiskAssessment table is mapped by the class `Jube.Data.Poco.CaseRiskAssessment` in `Jube.Data/Poco/CaseRiskAssessment.cs`.
