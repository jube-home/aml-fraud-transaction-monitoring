---
layout: default
title: CaseReportProfile
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseReportProfile

How a regulatory report is built for one FIU: the template, the schema or schemas the FIU issued, and the code lists. Append only: each import is a new version and the highest version is current. Built and validated by the Jube.RegulatoryReport engine.

The CaseReportProfile table is in the Cases area of the database schema and has 10 columns.

Dynamic SQL may not read the CaseReportProfile table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseReportProfile columns

```sql
CREATE TABLE "CaseReportProfile" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    -- The tenant the profile belongs to.
    "Name" character varying(100) NOT NULL,
    -- The profile name, for example the FIU and report type.
    "Version" integer NOT NULL,
    -- Starts at 1 and rises with each import; the highest is current.
    "Description" character varying(500),
    "TemplateXml" text NOT NULL,
    -- The report template with its jr: directives.
    "SchemaDocumentsJson" text NOT NULL,
    -- JSON object of file name to the XSD text the FIU issued.
    "CodeListsJson" text NOT NULL,
    -- JSON object of code list name to its value mappings.
    "CreatedUser" text NOT NULL,
    "CreatedDate" timestamp without time zone NOT NULL,
    CONSTRAINT "PK_CaseReportProfile" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseReportProfile" IS 'How a regulatory report is built for one FIU: the template, the schema or schemas the FIU issued, and the code lists. Append only: each import is a new version and the highest version is current. Built and validated by the Jube.RegulatoryReport engine.';
```

## CaseReportProfile indexes

```sql
CREATE UNIQUE INDEX "IX_CaseReportProfile_Version" ON "CaseReportProfile" USING btree ("TenantRegistryId", "Name", "Version");
```

## CaseReportProfile relationships

The CaseReportProfile table joins to these tables:

```text
"CaseReportProfile"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseReportProfile" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the CaseReportProfile table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseReportProfile["CaseReportProfile (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    CaseReportProfile }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseReportProfile", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseReportProfile code

The CaseReportProfile table is mapped by the class `Jube.Data.Poco.CaseReportProfile` in `Jube.Data/Poco/CaseReportProfile.cs`.
