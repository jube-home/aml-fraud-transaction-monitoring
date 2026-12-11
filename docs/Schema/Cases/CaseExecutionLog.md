---
layout: default
title: CaseExecutionLog
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseExecutionLog

One row per case search executed against the database, with the command, how long it took, how many rows came back and the error if it failed. This is where a slow case filter shows up.

The CaseExecutionLog table is in the Cases area of the database schema and has 9 columns.

Dynamic SQL may not read the CaseExecutionLog table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseExecutionLog columns

```sql
CREATE TABLE "CaseExecutionLog" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Command" text,
    "InError" smallint,
    "ErrorStack" text,
    "RowCount" integer,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "ResponseMs" integer,
    "TenantRegistryId" integer,
    CONSTRAINT "PK_CaseExecutionLog" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseExecutionLog_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "CaseExecutionLog" IS 'One row per case search executed against the database, with the command, how long it took, how many rows came back and the error if it failed. This is where a slow case filter shows up.';
```

## CaseExecutionLog indexes

The CaseExecutionLog table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## CaseExecutionLog relationships

The CaseExecutionLog table joins to these tables:

```text
"CaseExecutionLog"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "CaseExecutionLog" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the CaseExecutionLog table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseExecutionLog["CaseExecutionLog (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    CaseExecutionLog }o--o| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseExecutionLog", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseExecutionLog code

The CaseExecutionLog table is mapped by the class `Jube.Data.Poco.CaseExecutionLog` in `Jube.Data/Poco/CaseExecutionLog.cs`.
