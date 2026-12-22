---
layout: default
title: ExhaustiveInstanceJson
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveInstanceJson

The ExhaustiveInstanceJson table has no description on its mapped class.

The ExhaustiveInstanceJson table is in the Exhaustive area of the database schema and has 20 columns.

Dynamic SQL may not read the ExhaustiveInstanceJson table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ExhaustiveInstanceJson columns

```sql
CREATE TABLE "ExhaustiveInstanceJson" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "Name" character varying(256) NOT NULL,
    "SourceLabel" character varying(256),
    "ColumnsJson" jsonb,
    "ReportJson" jsonb,
    "ContentHash" character varying(64),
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
    CONSTRAINT "PK_ExhaustiveInstanceJson" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EIJson_TenantRegistry" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
```

## ExhaustiveInstanceJson indexes

```sql
CREATE INDEX "IX_EIJson_TenantRegistryId" ON "ExhaustiveInstanceJson" USING btree ("TenantRegistryId");
```

## ExhaustiveInstanceJson relationships

The ExhaustiveInstanceJson table joins to these tables:

```text
"ExhaustiveInstanceJson"."ImportId" = "Import"."Id" (by name, many to zero or one, "ExhaustiveInstanceJson" not readable by dynamic SQL)
"ExhaustiveInstanceJson"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "ExhaustiveInstanceJson" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the ExhaustiveInstanceJson table:

```text
"ExhaustiveInstanceJsonRow"."ExhaustiveInstanceJsonId" = "ExhaustiveInstanceJson"."Id" (declared, many to one, "ExhaustiveInstanceJsonRow" not readable by dynamic SQL, "ExhaustiveInstanceJson" not readable by dynamic SQL)
"ExhaustiveSearchInstance"."ExhaustiveInstanceJsonId" = "ExhaustiveInstanceJson"."Id" (declared, many to zero or one, "ExhaustiveInstanceJson" not readable by dynamic SQL)
"ExhaustiveSearchInstanceVersion"."ExhaustiveInstanceJsonId" = "ExhaustiveInstanceJson"."Id" (by name, many to zero or one, "ExhaustiveInstanceJson" not readable by dynamic SQL)
```

The diagram of the ExhaustiveInstanceJson table shows it with 5 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveInstanceJson["ExhaustiveInstanceJson (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId FK
        int ImportId
    }
    ExhaustiveInstanceJsonRow["ExhaustiveInstanceJsonRow (not readable by dynamic SQL)"] {
        int ExhaustiveInstanceJsonId FK
    }
    ExhaustiveSearchInstance {
        int ExhaustiveInstanceJsonId FK
    }
    ExhaustiveSearchInstanceVersion {
        int ExhaustiveInstanceJsonId
    }
    Import {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ExhaustiveInstanceJson }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    ExhaustiveInstanceJson }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    ExhaustiveInstanceJsonRow }o--|| ExhaustiveInstanceJson : "ExhaustiveInstanceJsonId = Id, declared, not readable by dynamic SQL"
    ExhaustiveSearchInstance }o--o| ExhaustiveInstanceJson : "ExhaustiveInstanceJsonId = Id, declared, not readable by dynamic SQL"
    ExhaustiveSearchInstanceVersion }o..o| ExhaustiveInstanceJson : "ExhaustiveInstanceJsonId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ExhaustiveInstanceJson", "ExhaustiveInstanceJsonRow", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ExhaustiveInstanceJson code

The ExhaustiveInstanceJson table is mapped by the class `Jube.Data.Poco.ExhaustiveInstanceJson` in `Jube.Data/Poco/ExhaustiveInstanceJson.cs`.
