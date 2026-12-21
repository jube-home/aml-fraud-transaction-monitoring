---
layout: default
title: CaseWorkflowFormRole
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowFormRole

Grants one role sight of one CaseWorkflowForm. This is an allow-list and not a restriction list: a CaseWorkflowForm with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins CaseWorkflowForm by CaseWorkflowFormGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.

The CaseWorkflowFormRole table is in the Case Workflows area of the database schema and has 11 columns.

Dynamic SQL may read the CaseWorkflowFormRole table.

## CaseWorkflowFormRole columns

```sql
CREATE TABLE "CaseWorkflowFormRole" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid,
    "CaseWorkflowFormGuid" uuid,
    "RoleRegistryGuid" uuid,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "ImportId" integer,
    CONSTRAINT "PK_CaseWorkflowFormRole" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseWorkflowFormRole" IS 'Grants one role sight of one CaseWorkflowForm. This is an allow-list and not a restriction list: a CaseWorkflowForm with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins CaseWorkflowForm by CaseWorkflowFormGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.';
```

## CaseWorkflowFormRole indexes

```sql
CREATE INDEX "IX_CaseWorkflowFormRole_CaseWorkflowFormGuid_RoleRegistryGuid" ON "CaseWorkflowFormRole" USING btree ("CaseWorkflowFormGuid", "RoleRegistryGuid");
CREATE UNIQUE INDEX "UX_CaseWorkflowFormRole_Grant" ON "CaseWorkflowFormRole" USING btree ("CaseWorkflowFormGuid", "RoleRegistryGuid") WHERE COALESCE("Deleted", 0) = 0;
```

## CaseWorkflowFormRole relationships

The CaseWorkflowFormRole table joins to these tables:

```text
"CaseWorkflowFormRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
```

The CaseWorkflowFormRole table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowFormRole"."CaseWorkflowFormGuid" = "CaseWorkflowForm"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowFormRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
```

The diagram of the CaseWorkflowFormRole table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflowForm {
        uuid Guid
    }
    CaseWorkflowFormRole {
        bigint Id PK
        uuid CaseWorkflowFormGuid
        uuid RoleRegistryGuid
        int ImportId
    }
    Import {
        int Id PK
    }
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"] {
        uuid Guid
    }
    CaseWorkflowFormRole }o..o{ CaseWorkflowForm : "CaseWorkflowFormGuid = Guid, mapped in code, direction unknown"
    CaseWorkflowFormRole }o..o| Import : "ImportId = Id, by name"
    CaseWorkflowFormRole }o..o{ RoleRegistry : "RoleRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RoleRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowFormRole code

The CaseWorkflowFormRole table is mapped by the class `Jube.Data.Poco.CaseWorkflowFormRole` in `Jube.Data/Poco/CaseWorkflowFormRole.cs`.
