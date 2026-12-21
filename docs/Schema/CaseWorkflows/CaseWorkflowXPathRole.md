---
layout: default
title: CaseWorkflowXPathRole
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowXPathRole

Grants one role sight of one CaseWorkflowXPath. This is an allow-list and not a restriction list: a CaseWorkflowXPath with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins CaseWorkflowXPath by CaseWorkflowXPathGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.

The CaseWorkflowXPathRole table is in the Case Workflows area of the database schema and has 11 columns.

Dynamic SQL may read the CaseWorkflowXPathRole table.

## CaseWorkflowXPathRole columns

```sql
CREATE TABLE "CaseWorkflowXPathRole" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid,
    "CaseWorkflowXPathGuid" uuid,
    "RoleRegistryGuid" uuid,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "ImportId" integer,
    CONSTRAINT "PK_CaseWorkflowXPathRole" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseWorkflowXPathRole" IS 'Grants one role sight of one CaseWorkflowXPath. This is an allow-list and not a restriction list: a CaseWorkflowXPath with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins CaseWorkflowXPath by CaseWorkflowXPathGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.';
```

## CaseWorkflowXPathRole indexes

```sql
CREATE INDEX "IX_CaseWorkflowXPathRole_CaseWorkflowXPathGuid_RoleRegistryGuid" ON "CaseWorkflowXPathRole" USING btree ("CaseWorkflowXPathGuid", "RoleRegistryGuid");
CREATE UNIQUE INDEX "UX_CaseWorkflowXPathRole_Grant" ON "CaseWorkflowXPathRole" USING btree ("CaseWorkflowXPathGuid", "RoleRegistryGuid") WHERE COALESCE("Deleted", 0) = 0;
```

## CaseWorkflowXPathRole relationships

The CaseWorkflowXPathRole table joins to these tables:

```text
"CaseWorkflowXPathRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
```

The CaseWorkflowXPathRole table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowXPathRole"."CaseWorkflowXPathGuid" = "CaseWorkflowXPath"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowXPathRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
```

The diagram of the CaseWorkflowXPathRole table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflowXPath {
        uuid Guid
    }
    CaseWorkflowXPathRole {
        bigint Id PK
        uuid CaseWorkflowXPathGuid
        uuid RoleRegistryGuid
        int ImportId
    }
    Import {
        int Id PK
    }
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"] {
        uuid Guid
    }
    CaseWorkflowXPathRole }o..o{ CaseWorkflowXPath : "CaseWorkflowXPathGuid = Guid, mapped in code, direction unknown"
    CaseWorkflowXPathRole }o..o| Import : "ImportId = Id, by name"
    CaseWorkflowXPathRole }o..o{ RoleRegistry : "RoleRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RoleRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowXPathRole code

The CaseWorkflowXPathRole table is mapped by the class `Jube.Data.Poco.CaseWorkflowXPathRole` in `Jube.Data/Poco/CaseWorkflowXPathRole.cs`.
