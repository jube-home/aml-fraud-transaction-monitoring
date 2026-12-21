---
layout: default
title: CaseReportVersion
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseReportVersion

One version of a report, append only. Holds the exact data given to the report engine, the hash of the XML it produced and the result of its last validation.

The CaseReportVersion table is in the Cases area of the database schema and has 10 columns.

Dynamic SQL may not read the CaseReportVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseReportVersion columns

```sql
CREATE TABLE "CaseReportVersion" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseReportId" bigint NOT NULL,
    -- The row this earlier state belongs to, matching CaseReport.Id.
    "Version" integer NOT NULL,
    -- The version number, from 1.
    "SupersedesVersion" integer,
    -- The earlier version this one corrects, when it follows an FIU rejection.
    "DataJson" text NOT NULL,
    -- JSON: the case facts, the narrative and the fields the analyst entered, as given to the engine.
    "Xml" text,
    -- The generated report XML, once validated. Kept here and not as a case file, because a case file hangs off a case note or research and so would reveal the report to everyone who can read the case.
    "PayloadSha256" character varying(64),
    -- SHA-256 of the generated XML, as stored and as downloaded.
    "IssuesJson" text,
    -- JSON list of the issues the last validation found, with data and element paths.
    "CreatedUser" text NOT NULL,
    "CreatedDate" timestamp without time zone NOT NULL,
    CONSTRAINT "PK_CaseReportVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseReportVersion_CaseReportId_CaseReport_Id" FOREIGN KEY ("CaseReportId") REFERENCES "CaseReport" ("Id")
);
COMMENT ON TABLE "CaseReportVersion" IS 'One version of a report, append only. Holds the exact data given to the report engine, the hash of the XML it produced and the result of its last validation.';
```

## CaseReportVersion indexes

```sql
CREATE UNIQUE INDEX "IX_CaseReportVersion_Version" ON "CaseReportVersion" USING btree ("CaseReportId", "Version");
```

## CaseReportVersion relationships

The CaseReportVersion table joins to these tables:

```text
"CaseReportVersion"."CaseReportId" = "CaseReport"."Id" (declared, many to one, "CaseReportVersion" not readable by dynamic SQL, "CaseReport" not readable by dynamic SQL)
```

The diagram of the CaseReportVersion table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseReport["CaseReport (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CaseReportVersion["CaseReportVersion (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint CaseReportId FK
    }
    CaseReportVersion }o--|| CaseReport : "CaseReportId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseReport", "CaseReportVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseReportVersion code

The CaseReportVersion table is mapped by the class `Jube.Data.Poco.CaseReportVersion` in `Jube.Data/Poco/CaseReportVersion.cs`.
