---
layout: default
title: CaseReport
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseReport

A regulatory report filed about a case. It exists only as part of a case. Visible only to holders of the File, Approve or View Case Reports permissions, so that the existence of a report is not disclosed to anyone who does not need to know.

The CaseReport table is in the Cases area of the database schema and has 18 columns.

Dynamic SQL may not read the CaseReport table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseReport columns

```sql
CREATE TABLE "CaseReport" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    -- The tenant the case belongs to.
    "CaseId" integer NOT NULL,
    -- The case the report is about. Joins Case on Id.
    "CaseKey" text,
    -- The case key name, copied from the case.
    "CaseKeyValue" text,
    -- The case key value, copied from the case.
    "ProfileName" character varying(100) NOT NULL,
    -- The profile used. Joins CaseReportProfile on Name.
    "ProfileVersion" integer NOT NULL,
    -- The profile version the report was started with.
    "ReportCode" character varying(50) NOT NULL,
    -- The FIU report type, for example a suspicious activity or suspicious transaction report code.
    "StateId" smallint NOT NULL,
    -- Enumeration (CaseReportState): 1 Draft, 2 Validated, 3 Pending approval, 4 Approved, 5 Submitted, 6 Acknowledged, 7 Rejected by the FIU, 8 Withdrawn.
    "CurrentVersion" integer NOT NULL,
    -- The version of the report now in force. Versions are never edited once validated.
    "FiuReference" character varying(200),
    -- The reference the FIU gave on receipt, recorded by hand.
    "CreatedUser" text NOT NULL,
    "CreatedDate" timestamp without time zone NOT NULL,
    "UpdatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "SubmittedUser" text,
    -- Who recorded the report as submitted.
    "SubmittedDate" timestamp without time zone,
    -- UTC. When it was recorded as submitted.
    CONSTRAINT "PK_CaseReport" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseReport_CaseId_Case_Id" FOREIGN KEY ("CaseId") REFERENCES "Case" ("Id")
);
COMMENT ON TABLE "CaseReport" IS 'A regulatory report filed about a case. It exists only as part of a case. Visible only to holders of the File, Approve or View Case Reports permissions, so that the existence of a report is not disclosed to anyone who does not need to know.';
```

## CaseReport indexes

```sql
CREATE INDEX "IX_CaseReport_CaseId" ON "CaseReport" USING btree ("CaseId");
CREATE UNIQUE INDEX "IX_CaseReport_Guid" ON "CaseReport" USING btree ("Guid");
CREATE INDEX "IX_CaseReport_State" ON "CaseReport" USING btree ("TenantRegistryId", "StateId");
```

## CaseReport relationships

The CaseReport table joins to these tables:

```text
"CaseReport"."CaseId" = "Case"."Id" (declared, many to one, "CaseReport" not readable by dynamic SQL)
"CaseReport"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseReport" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the CaseReport table:

```text
"CaseReportApproval"."CaseReportId" = "CaseReport"."Id" (declared, many to one, "CaseReportApproval" not readable by dynamic SQL, "CaseReport" not readable by dynamic SQL)
"CaseReportFeedback"."CaseReportId" = "CaseReport"."Id" (declared, many to one, "CaseReportFeedback" not readable by dynamic SQL, "CaseReport" not readable by dynamic SQL)
"CaseReportVersion"."CaseReportId" = "CaseReport"."Id" (declared, many to one, "CaseReportVersion" not readable by dynamic SQL, "CaseReport" not readable by dynamic SQL)
```

The diagram of the CaseReport table shows it with 5 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseReport["CaseReport (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
        int CaseId FK
    }
    CaseReportApproval["CaseReportApproval (not readable by dynamic SQL)"] {
        bigint CaseReportId FK
    }
    CaseReportFeedback["CaseReportFeedback (not readable by dynamic SQL)"] {
        bigint CaseReportId FK
    }
    CaseReportVersion["CaseReportVersion (not readable by dynamic SQL)"] {
        bigint CaseReportId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    CaseReport }o--|| Case : "CaseId = Id, declared, not readable by dynamic SQL"
    CaseReport }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
    CaseReportApproval }o--|| CaseReport : "CaseReportId = Id, declared, not readable by dynamic SQL"
    CaseReportFeedback }o--|| CaseReport : "CaseReportId = Id, declared, not readable by dynamic SQL"
    CaseReportVersion }o--|| CaseReport : "CaseReportId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseReport", "CaseReportApproval", "CaseReportFeedback", "CaseReportVersion", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseReport code

The CaseReport table is mapped by the class `Jube.Data.Poco.CaseReport` in `Jube.Data/Poco/CaseReport.cs`.
