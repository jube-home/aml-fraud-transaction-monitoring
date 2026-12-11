---
layout: default
title: CaseWorkflowRole
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowRole

Grants one role sight of one CaseWorkflow. This is an allow-list and not a restriction list: a CaseWorkflow with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins CaseWorkflow by CaseWorkflowGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.

The CaseWorkflowRole table is in the Case Workflows area of the database schema and has 11 columns.

Dynamic SQL may read the CaseWorkflowRole table.

## CaseWorkflowRole columns

```sql
CREATE TABLE "CaseWorkflowRole" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid,
    "CaseWorkflowGuid" uuid,
    "RoleRegistryGuid" uuid,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "ImportId" integer,
    CONSTRAINT "PK_CaseWorkflowRole" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseWorkflowRole" IS 'Grants one role sight of one CaseWorkflow. This is an allow-list and not a restriction list: a CaseWorkflow with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins CaseWorkflow by CaseWorkflowGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.';
```

## CaseWorkflowRole indexes

```sql
CREATE INDEX "IX_CaseWorkflowRole_CaseWorkflowGuid_RoleRegistryGuid" ON "CaseWorkflowRole" USING btree ("CaseWorkflowGuid", "RoleRegistryGuid");
CREATE UNIQUE INDEX "UX_CaseWorkflowRole_Grant" ON "CaseWorkflowRole" USING btree ("CaseWorkflowGuid", "RoleRegistryGuid") WHERE COALESCE("Deleted", 0) = 0;
```

## CaseWorkflowRole relationships

The CaseWorkflowRole table joins to these tables:

```text
"CaseWorkflowRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
```

The CaseWorkflowRole table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowRole"."CaseWorkflowGuid" = "CaseWorkflow"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
```

The diagram of the CaseWorkflowRole table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        uuid Guid
    }
    CaseWorkflowRole {
        bigint Id PK
        uuid CaseWorkflowGuid
        uuid RoleRegistryGuid
        int ImportId
    }
    Import {
        int Id PK
    }
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"] {
        uuid Guid
    }
    CaseWorkflowRole }o..o{ CaseWorkflow : "CaseWorkflowGuid = Guid, mapped in code, direction unknown"
    CaseWorkflowRole }o..o| Import : "ImportId = Id, by name"
    CaseWorkflowRole }o..o{ RoleRegistry : "RoleRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RoleRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowRole code

The CaseWorkflowRole table is mapped by the class `Jube.Data.Poco.CaseWorkflowRole` in `Jube.Data/Poco/CaseWorkflowRole.cs`.
