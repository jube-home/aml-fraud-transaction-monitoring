---
layout: default
title: CaseReportFeedback
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseReportFeedback

What the FIU said about a submitted report, recorded by hand: acknowledgement, rejection or a request for information.

The CaseReportFeedback table is in the Cases area of the database schema and has 9 columns.

Dynamic SQL may not read the CaseReportFeedback table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseReportFeedback columns

```sql
CREATE TABLE "CaseReportFeedback" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseReportId" bigint NOT NULL,
    -- The report the feedback is about, matching CaseReport.Id.
    "ReportVersion" integer NOT NULL,
    -- The version of the report the feedback is about.
    "KindId" smallint NOT NULL,
    -- Enumeration (CaseReportFeedbackKind): 1 Acknowledged, 2 Rejected, 3 Information requested.
    "Message" character varying(2000),
    -- The FIU's message.
    "FieldPath" character varying(500),
    -- The field the FIU said was wrong, when it said.
    "ReceivedDate" timestamp without time zone NOT NULL,
    -- UTC. When the FIU responded.
    "RecordedUser" text NOT NULL,
    -- The user who recorded the feedback.
    "CreatedDate" timestamp without time zone NOT NULL,
    CONSTRAINT "PK_CaseReportFeedback" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseReportFeedback_CaseReportId_CaseReport_Id" FOREIGN KEY ("CaseReportId") REFERENCES "CaseReport" ("Id")
);
COMMENT ON TABLE "CaseReportFeedback" IS 'What the FIU said about a submitted report, recorded by hand: acknowledgement, rejection or a request for information.';
```

## CaseReportFeedback indexes

```sql
CREATE INDEX "IX_CaseReportFeedback_CaseReportId" ON "CaseReportFeedback" USING btree ("CaseReportId");
```

## CaseReportFeedback relationships

The CaseReportFeedback table joins to these tables:

```text
"CaseReportFeedback"."CaseReportId" = "CaseReport"."Id" (declared, many to one, "CaseReportFeedback" not readable by dynamic SQL, "CaseReport" not readable by dynamic SQL)
```

The diagram of the CaseReportFeedback table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseReport["CaseReport (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CaseReportFeedback["CaseReportFeedback (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint CaseReportId FK
    }
    CaseReportFeedback }o--|| CaseReport : "CaseReportId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseReport", "CaseReportFeedback". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseReportFeedback code

The CaseReportFeedback table is mapped by the class `Jube.Data.Poco.CaseReportFeedback` in `Jube.Data/Poco/CaseReportFeedback.cs`.
