---
layout: default
title: CaseWorkflowMacroRole
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowMacroRole

Grants one role sight of one CaseWorkflowMacro. This is an allow-list and not a restriction list: a CaseWorkflowMacro with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins CaseWorkflowMacro by CaseWorkflowMacroGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.

The CaseWorkflowMacroRole table is in the Case Workflows area of the database schema and has 11 columns.

Dynamic SQL may read the CaseWorkflowMacroRole table.

## CaseWorkflowMacroRole columns

```sql
CREATE TABLE "CaseWorkflowMacroRole" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid,
    "CaseWorkflowMacroGuid" uuid,
    "RoleRegistryGuid" uuid,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "ImportId" integer,
    CONSTRAINT "PK_CaseWorkflowMacroRole" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseWorkflowMacroRole" IS 'Grants one role sight of one CaseWorkflowMacro. This is an allow-list and not a restriction list: a CaseWorkflowMacro with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins CaseWorkflowMacro by CaseWorkflowMacroGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.';
```

## CaseWorkflowMacroRole indexes

```sql
CREATE INDEX "IX_CaseWorkflowMacroRole_CaseWorkflowMacroGuid_RoleRegistryGuid" ON "CaseWorkflowMacroRole" USING btree ("CaseWorkflowMacroGuid", "RoleRegistryGuid");
CREATE UNIQUE INDEX "UX_CaseWorkflowMacroRole_Grant" ON "CaseWorkflowMacroRole" USING btree ("CaseWorkflowMacroGuid", "RoleRegistryGuid") WHERE COALESCE("Deleted", 0) = 0;
```

## CaseWorkflowMacroRole relationships

The CaseWorkflowMacroRole table joins to these tables:

```text
"CaseWorkflowMacroRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
```

The CaseWorkflowMacroRole table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowMacroRole"."CaseWorkflowMacroGuid" = "CaseWorkflowMacro"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowMacroRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
```

The diagram of the CaseWorkflowMacroRole table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflowMacro {
        uuid Guid
    }
    CaseWorkflowMacroRole {
        bigint Id PK
        uuid CaseWorkflowMacroGuid
        uuid RoleRegistryGuid
        int ImportId
    }
    Import {
        int Id PK
    }
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"] {
        uuid Guid
    }
    CaseWorkflowMacroRole }o..o{ CaseWorkflowMacro : "CaseWorkflowMacroGuid = Guid, mapped in code, direction unknown"
    CaseWorkflowMacroRole }o..o| Import : "ImportId = Id, by name"
    CaseWorkflowMacroRole }o..o{ RoleRegistry : "RoleRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RoleRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowMacroRole code

The CaseWorkflowMacroRole table is mapped by the class `Jube.Data.Poco.CaseWorkflowMacroRole` in `Jube.Data/Poco/CaseWorkflowMacroRole.cs`.
