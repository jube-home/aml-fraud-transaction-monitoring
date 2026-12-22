---
layout: default
title: CaseWorkflowDisplayRole
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowDisplayRole

Grants one role sight of one CaseWorkflowDisplay. This is an allow-list and not a restriction list: a CaseWorkflowDisplay with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins CaseWorkflowDisplay by CaseWorkflowDisplayGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.

The CaseWorkflowDisplayRole table is in the Case Workflows area of the database schema and has 11 columns.

Dynamic SQL may read the CaseWorkflowDisplayRole table.

## CaseWorkflowDisplayRole columns

```sql
CREATE TABLE "CaseWorkflowDisplayRole" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid,
    "CaseWorkflowDisplayGuid" uuid,
    "RoleRegistryGuid" uuid,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "ImportId" integer,
    CONSTRAINT "PK_CaseWorkflowDisplayRole" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseWorkflowDisplayRole" IS 'Grants one role sight of one CaseWorkflowDisplay. This is an allow-list and not a restriction list: a CaseWorkflowDisplay with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins CaseWorkflowDisplay by CaseWorkflowDisplayGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.';
```

## CaseWorkflowDisplayRole indexes

```sql
CREATE INDEX "IX_CaseWorkflowDisplayRole_CaseWorkflowDisplayGuid_RoleRegistry" ON "CaseWorkflowDisplayRole" USING btree ("CaseWorkflowDisplayGuid", "RoleRegistryGuid");
CREATE UNIQUE INDEX "UX_CaseWorkflowDisplayRole_Grant" ON "CaseWorkflowDisplayRole" USING btree ("CaseWorkflowDisplayGuid", "RoleRegistryGuid") WHERE COALESCE("Deleted", 0) = 0;
```

## CaseWorkflowDisplayRole relationships

The CaseWorkflowDisplayRole table joins to these tables:

```text
"CaseWorkflowDisplayRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
```

The CaseWorkflowDisplayRole table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowDisplayRole"."CaseWorkflowDisplayGuid" = "CaseWorkflowDisplay"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowDisplayRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
```

The diagram of the CaseWorkflowDisplayRole table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflowDisplay {
        uuid Guid
    }
    CaseWorkflowDisplayRole {
        bigint Id PK
        uuid CaseWorkflowDisplayGuid
        uuid RoleRegistryGuid
        int ImportId
    }
    Import {
        int Id PK
    }
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"] {
        uuid Guid
    }
    CaseWorkflowDisplayRole }o..o{ CaseWorkflowDisplay : "CaseWorkflowDisplayGuid = Guid, mapped in code, direction unknown"
    CaseWorkflowDisplayRole }o..o| Import : "ImportId = Id, by name"
    CaseWorkflowDisplayRole }o..o{ RoleRegistry : "RoleRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RoleRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowDisplayRole code

The CaseWorkflowDisplayRole table is mapped by the class `Jube.Data.Poco.CaseWorkflowDisplayRole` in `Jube.Data/Poco/CaseWorkflowDisplayRole.cs`.
