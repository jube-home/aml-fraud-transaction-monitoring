---
layout: default
title: CaseWorkflowFilterRole
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowFilterRole

Grants one role sight of one CaseWorkflowFilter. This is an allow-list and not a restriction list: a CaseWorkflowFilter with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins CaseWorkflowFilter by CaseWorkflowFilterGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.

The CaseWorkflowFilterRole table is in the Case Workflows area of the database schema and has 11 columns.

Dynamic SQL may read the CaseWorkflowFilterRole table.

## CaseWorkflowFilterRole columns

```sql
CREATE TABLE "CaseWorkflowFilterRole" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid,
    "CaseWorkflowFilterGuid" uuid,
    "RoleRegistryGuid" uuid,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "ImportId" integer,
    CONSTRAINT "PK_CaseWorkflowFilterRole" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseWorkflowFilterRole" IS 'Grants one role sight of one CaseWorkflowFilter. This is an allow-list and not a restriction list: a CaseWorkflowFilter with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins CaseWorkflowFilter by CaseWorkflowFilterGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.';
```

## CaseWorkflowFilterRole indexes

```sql
CREATE INDEX "IX_CaseWorkflowFilterRole_CaseWorkflowFilterGuid_RoleRegistryGu" ON "CaseWorkflowFilterRole" USING btree ("CaseWorkflowFilterGuid", "RoleRegistryGuid");
CREATE UNIQUE INDEX "UX_CaseWorkflowFilterRole_Grant" ON "CaseWorkflowFilterRole" USING btree ("CaseWorkflowFilterGuid", "RoleRegistryGuid") WHERE COALESCE("Deleted", 0) = 0;
```

## CaseWorkflowFilterRole relationships

The CaseWorkflowFilterRole table joins to these tables:

```text
"CaseWorkflowFilterRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
```

The CaseWorkflowFilterRole table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowFilterRole"."CaseWorkflowFilterGuid" = "CaseWorkflowFilter"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowFilterRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
```

The diagram of the CaseWorkflowFilterRole table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflowFilter {
        uuid Guid
    }
    CaseWorkflowFilterRole {
        bigint Id PK
        uuid CaseWorkflowFilterGuid
        uuid RoleRegistryGuid
        int ImportId
    }
    Import {
        int Id PK
    }
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"] {
        uuid Guid
    }
    CaseWorkflowFilterRole }o..o{ CaseWorkflowFilter : "CaseWorkflowFilterGuid = Guid, mapped in code, direction unknown"
    CaseWorkflowFilterRole }o..o| Import : "ImportId = Id, by name"
    CaseWorkflowFilterRole }o..o{ RoleRegistry : "RoleRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RoleRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowFilterRole code

The CaseWorkflowFilterRole table is mapped by the class `Jube.Data.Poco.CaseWorkflowFilterRole` in `Jube.Data/Poco/CaseWorkflowFilterRole.cs`.
