---
layout: default
title: CaseWorkflowActionRole
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowActionRole

Grants one role sight of one CaseWorkflowAction. This is an allow-list and not a restriction list: a CaseWorkflowAction with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins CaseWorkflowAction by CaseWorkflowActionGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.

The CaseWorkflowActionRole table is in the Case Workflows area of the database schema and has 11 columns.

Dynamic SQL may read the CaseWorkflowActionRole table.

## CaseWorkflowActionRole columns

```sql
CREATE TABLE "CaseWorkflowActionRole" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid,
    "CaseWorkflowActionGuid" uuid,
    "RoleRegistryGuid" uuid,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "ImportId" integer,
    CONSTRAINT "PK_CaseWorkflowActionRole" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseWorkflowActionRole" IS 'Grants one role sight of one CaseWorkflowAction. This is an allow-list and not a restriction list: a CaseWorkflowAction with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins CaseWorkflowAction by CaseWorkflowActionGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.';
```

## CaseWorkflowActionRole indexes

```sql
CREATE INDEX "IX_CaseWorkflowActionRole_CaseWorkflowActionGuid_RoleRegistryGu" ON "CaseWorkflowActionRole" USING btree ("CaseWorkflowActionGuid", "RoleRegistryGuid");
CREATE UNIQUE INDEX "UX_CaseWorkflowActionRole_Grant" ON "CaseWorkflowActionRole" USING btree ("CaseWorkflowActionGuid", "RoleRegistryGuid") WHERE COALESCE("Deleted", 0) = 0;
```

## CaseWorkflowActionRole relationships

The CaseWorkflowActionRole table joins to these tables:

```text
"CaseWorkflowActionRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
```

The CaseWorkflowActionRole table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowActionRole"."CaseWorkflowActionGuid" = "CaseWorkflowAction"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowActionRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
```

The diagram of the CaseWorkflowActionRole table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflowAction {
        uuid Guid
    }
    CaseWorkflowActionRole {
        bigint Id PK
        uuid CaseWorkflowActionGuid
        uuid RoleRegistryGuid
        int ImportId
    }
    Import {
        int Id PK
    }
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"] {
        uuid Guid
    }
    CaseWorkflowActionRole }o..o{ CaseWorkflowAction : "CaseWorkflowActionGuid = Guid, mapped in code, direction unknown"
    CaseWorkflowActionRole }o..o| Import : "ImportId = Id, by name"
    CaseWorkflowActionRole }o..o{ RoleRegistry : "RoleRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RoleRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowActionRole code

The CaseWorkflowActionRole table is mapped by the class `Jube.Data.Poco.CaseWorkflowActionRole` in `Jube.Data/Poco/CaseWorkflowActionRole.cs`.
