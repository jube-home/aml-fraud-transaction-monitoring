---
layout: default
title: RoleRegistryVersion
parent: Security and Tenancy Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RoleRegistryVersion

Audit history for RoleRegistry. On update the superseded RoleRegistry row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. RoleRegistryId points back at the live row. See RoleRegistry for what the columns mean.

The RoleRegistryVersion table is in the Security and Tenancy area of the database schema and has 17 columns.

Dynamic SQL may not read the RoleRegistryVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RoleRegistryVersion columns

```sql
CREATE TABLE "RoleRegistryVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "RoleRegistryId" integer,
    "Guid" uuid,
    "Name" text,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "DeletedDate" text,
    "DeletedUser" text,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "Version" integer,
    "TenantRegistryId" integer,
    "Description" character varying(500),
    -- The Description the Role Registry carried at the moment this superseded version was copied out of the live row in RoleRegistry.
    "DefaultTemplateGuid" uuid,
    -- The DefaultTemplateGuid the Role Registry carried at the moment this superseded version was copied out of the live row in RoleRegistry.
    CONSTRAINT "PK_RoleRegistryVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_RoleRegistryVersion_RoleRegistryId_RoleRegistry_Id" FOREIGN KEY ("RoleRegistryId") REFERENCES "RoleRegistry" ("Id")
);
COMMENT ON TABLE "RoleRegistryVersion" IS 'Audit history for RoleRegistry. On update the superseded RoleRegistry row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. RoleRegistryId points back at the live row. See RoleRegistry for what the columns mean.';
```

## RoleRegistryVersion indexes

The RoleRegistryVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## RoleRegistryVersion relationships

The RoleRegistryVersion table joins to these tables:

```text
"RoleRegistryVersion"."RoleRegistryId" = "RoleRegistry"."Id" (declared, many to zero or one, "RoleRegistryVersion" not readable by dynamic SQL, "RoleRegistry" not readable by dynamic SQL)
"RoleRegistryVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "RoleRegistryVersion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the RoleRegistryVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    RoleRegistryVersion["RoleRegistryVersion (not readable by dynamic SQL)"] {
        int Id PK
        int RoleRegistryId FK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    RoleRegistryVersion }o--o| RoleRegistry : "RoleRegistryId = Id, declared, not readable by dynamic SQL"
    RoleRegistryVersion }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RoleRegistry", "RoleRegistryVersion", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## RoleRegistryVersion code

The RoleRegistryVersion table is mapped by the class `Jube.Data.Poco.RoleRegistryVersion` in `Jube.Data/Poco/RoleRegistryVersion.cs`.
