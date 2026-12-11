---
layout: default
title: CaseWorkflowStatusRole
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowStatusRole

Grants one role sight of one CaseWorkflowStatus. This is an allow-list and not a restriction list: a CaseWorkflowStatus with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins CaseWorkflowStatus by CaseWorkflowStatusGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.

The CaseWorkflowStatusRole table is in the Case Workflows area of the database schema and has 11 columns.

Dynamic SQL may read the CaseWorkflowStatusRole table.

## CaseWorkflowStatusRole columns

```sql
CREATE TABLE "CaseWorkflowStatusRole" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid,
    "CaseWorkflowStatusGuid" uuid,
    "RoleRegistryGuid" uuid,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "ImportId" integer,
    CONSTRAINT "PK_CaseWorkflowStatusRole" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseWorkflowStatusRole" IS 'Grants one role sight of one CaseWorkflowStatus. This is an allow-list and not a restriction list: a CaseWorkflowStatus with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins CaseWorkflowStatus by CaseWorkflowStatusGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.';
```

## CaseWorkflowStatusRole indexes

```sql
CREATE INDEX "IX_CaseWorkflowStatusRole_CaseWorkflowStatusGuid_RoleRegistryGu" ON "CaseWorkflowStatusRole" USING btree ("CaseWorkflowStatusGuid", "RoleRegistryGuid");
CREATE UNIQUE INDEX "UX_CaseWorkflowStatusRole_Grant" ON "CaseWorkflowStatusRole" USING btree ("CaseWorkflowStatusGuid", "RoleRegistryGuid") WHERE COALESCE("Deleted", 0) = 0;
```

## CaseWorkflowStatusRole relationships

The CaseWorkflowStatusRole table joins to these tables:

```text
"CaseWorkflowStatusRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
```

The CaseWorkflowStatusRole table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowStatusRole"."CaseWorkflowStatusGuid" = "CaseWorkflowStatus"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowStatusRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
```

The diagram of the CaseWorkflowStatusRole table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflowStatus {
        uuid Guid
    }
    CaseWorkflowStatusRole {
        bigint Id PK
        uuid CaseWorkflowStatusGuid
        uuid RoleRegistryGuid
        int ImportId
    }
    Import {
        int Id PK
    }
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"] {
        uuid Guid
    }
    CaseWorkflowStatusRole }o..o{ CaseWorkflowStatus : "CaseWorkflowStatusGuid = Guid, mapped in code, direction unknown"
    CaseWorkflowStatusRole }o..o| Import : "ImportId = Id, by name"
    CaseWorkflowStatusRole }o..o{ RoleRegistry : "RoleRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RoleRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowStatusRole code

The CaseWorkflowStatusRole table is mapped by the class `Jube.Data.Poco.CaseWorkflowStatusRole` in `Jube.Data/Poco/CaseWorkflowStatusRole.cs`.
