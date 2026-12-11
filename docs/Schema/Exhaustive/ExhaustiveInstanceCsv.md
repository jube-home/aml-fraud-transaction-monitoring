---
layout: default
title: ExhaustiveInstanceCsv
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveInstanceCsv

The ExhaustiveInstanceCsv table has no description on its mapped class.

The ExhaustiveInstanceCsv table is in the Exhaustive area of the database schema and has 20 columns.

Dynamic SQL may not read the ExhaustiveInstanceCsv table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ExhaustiveInstanceCsv columns

```sql
CREATE TABLE "ExhaustiveInstanceCsv" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "Name" character varying(256) NOT NULL,
    "FileName" character varying(256),
    "ColumnsJson" jsonb,
    "ReportJson" jsonb,
    "DependentColumnIndex" integer,
    "RowCount" bigint DEFAULT (0) NOT NULL,
    "SizeBytes" bigint DEFAULT (0) NOT NULL,
    "StatusId" smallint DEFAULT (0) NOT NULL,
    "CreatedUser" character varying(256),
    "CreatedDate" timestamp without time zone,
    "UpdatedDate" timestamp without time zone,
    "Version" integer,
    "Deleted" smallint,
    "DeletedUser" character varying(256),
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    "DelimiterId" smallint,
    CONSTRAINT "PK_ExhaustiveInstanceCsv" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EICsv_TenantRegistry" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
```

## ExhaustiveInstanceCsv indexes

```sql
CREATE INDEX "IX_EICsv_TenantRegistryId" ON "ExhaustiveInstanceCsv" USING btree ("TenantRegistryId");
```

## ExhaustiveInstanceCsv relationships

The ExhaustiveInstanceCsv table joins to these tables:

```text
"ExhaustiveInstanceCsv"."ImportId" = "Import"."Id" (by name, many to zero or one, "ExhaustiveInstanceCsv" not readable by dynamic SQL)
"ExhaustiveInstanceCsv"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "ExhaustiveInstanceCsv" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the ExhaustiveInstanceCsv table:

```text
"ExhaustiveInstanceCsvRow"."ExhaustiveInstanceCsvId" = "ExhaustiveInstanceCsv"."Id" (declared, many to one, "ExhaustiveInstanceCsvRow" not readable by dynamic SQL, "ExhaustiveInstanceCsv" not readable by dynamic SQL)
"ExhaustiveSearchInstance"."ExhaustiveInstanceCsvId" = "ExhaustiveInstanceCsv"."Id" (declared, many to zero or one, "ExhaustiveInstanceCsv" not readable by dynamic SQL)
"ExhaustiveSearchInstanceVersion"."ExhaustiveInstanceCsvId" = "ExhaustiveInstanceCsv"."Id" (by name, many to zero or one, "ExhaustiveInstanceCsv" not readable by dynamic SQL)
```

The diagram of the ExhaustiveInstanceCsv table shows it with 5 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveInstanceCsv["ExhaustiveInstanceCsv (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId FK
        int ImportId
    }
    ExhaustiveInstanceCsvRow["ExhaustiveInstanceCsvRow (not readable by dynamic SQL)"] {
        int ExhaustiveInstanceCsvId FK
    }
    ExhaustiveSearchInstance {
        int ExhaustiveInstanceCsvId FK
    }
    ExhaustiveSearchInstanceVersion {
        int ExhaustiveInstanceCsvId
    }
    Import {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ExhaustiveInstanceCsv }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    ExhaustiveInstanceCsv }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    ExhaustiveInstanceCsvRow }o--|| ExhaustiveInstanceCsv : "ExhaustiveInstanceCsvId = Id, declared, not readable by dynamic SQL"
    ExhaustiveSearchInstance }o--o| ExhaustiveInstanceCsv : "ExhaustiveInstanceCsvId = Id, declared, not readable by dynamic SQL"
    ExhaustiveSearchInstanceVersion }o..o| ExhaustiveInstanceCsv : "ExhaustiveInstanceCsvId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ExhaustiveInstanceCsv", "ExhaustiveInstanceCsvRow", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ExhaustiveInstanceCsv code

The ExhaustiveInstanceCsv table is mapped by the class `Jube.Data.Poco.ExhaustiveInstanceCsv` in `Jube.Data/Poco/ExhaustiveInstanceCsv.cs`.
