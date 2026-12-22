---
layout: default
title: CaseReportApproval
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseReportApproval

The second person's decision on a report version: approved, or rejected with a note. Never the author.

The CaseReportApproval table is in the Cases area of the database schema and has 7 columns.

Dynamic SQL may not read the CaseReportApproval table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseReportApproval columns

```sql
CREATE TABLE "CaseReportApproval" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseReportId" bigint NOT NULL,
    -- The report the decision is about, matching CaseReport.Id.
    "ReportVersion" integer NOT NULL,
    -- The version of the report that was decided.
    "DecisionId" smallint NOT NULL,
    -- Enumeration (CaseReportDecision): 1 Approved, 2 Rejected.
    "Note" character varying(1000),
    -- The reason given with the decision.
    "CreatedUser" text NOT NULL,
    "CreatedDate" timestamp without time zone NOT NULL,
    CONSTRAINT "PK_CaseReportApproval" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseReportApproval_CaseReportId_CaseReport_Id" FOREIGN KEY ("CaseReportId") REFERENCES "CaseReport" ("Id")
);
COMMENT ON TABLE "CaseReportApproval" IS 'The second person''s decision on a report version: approved, or rejected with a note. Never the author.';
```

## CaseReportApproval indexes

```sql
CREATE INDEX "IX_CaseReportApproval_CaseReportId" ON "CaseReportApproval" USING btree ("CaseReportId");
```

## CaseReportApproval relationships

The CaseReportApproval table joins to these tables:

```text
"CaseReportApproval"."CaseReportId" = "CaseReport"."Id" (declared, many to one, "CaseReportApproval" not readable by dynamic SQL, "CaseReport" not readable by dynamic SQL)
```

The diagram of the CaseReportApproval table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseReport["CaseReport (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CaseReportApproval["CaseReportApproval (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint CaseReportId FK
    }
    CaseReportApproval }o--|| CaseReport : "CaseReportId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseReport", "CaseReportApproval". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseReportApproval code

The CaseReportApproval table is mapped by the class `Jube.Data.Poco.CaseReportApproval` in `Jube.Data/Poco/CaseReportApproval.cs`.
