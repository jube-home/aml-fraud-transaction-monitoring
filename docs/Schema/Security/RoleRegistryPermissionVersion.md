---
layout: default
title: RoleRegistryPermissionVersion
parent: Security and Tenancy Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RoleRegistryPermissionVersion

Audit history for RoleRegistryPermission. On update the superseded RoleRegistryPermission row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. RoleRegistryPermissionId points back at the live row. See RoleRegistryPermission for what the columns mean.

The RoleRegistryPermissionVersion table is in the Security and Tenancy area of the database schema and has 16 columns.

Dynamic SQL may not read the RoleRegistryPermissionVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RoleRegistryPermissionVersion columns

```sql
CREATE TABLE "RoleRegistryPermissionVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "RoleRegistryPermissionId" integer,
    "Guid" uuid,
    "RoleRegistryId" integer,
    "PermissionSpecificationId" integer,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedUser" text,
    "DeletedDate" timestamp without time zone,
    "InheritedId" integer,
    "Version" integer,
    CONSTRAINT "PK_RoleRegistryPermissionVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_RoleRegistryPermissionVersion_RoleRegistryPermissionId_RoleR" FOREIGN KEY ("RoleRegistryPermissionId") REFERENCES "RoleRegistryPermission" ("Id")
);
COMMENT ON TABLE "RoleRegistryPermissionVersion" IS 'Audit history for RoleRegistryPermission. On update the superseded RoleRegistryPermission row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. RoleRegistryPermissionId points back at the live row. See RoleRegistryPermission for what the columns mean.';
```

## RoleRegistryPermissionVersion indexes

The RoleRegistryPermissionVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## RoleRegistryPermissionVersion relationships

The RoleRegistryPermissionVersion table joins to these tables:

```text
"RoleRegistryPermissionVersion"."PermissionSpecificationId" = "PermissionSpecification"."Id" (by name, many to zero or one, "RoleRegistryPermissionVersion" not readable by dynamic SQL)
"RoleRegistryPermissionVersion"."RoleRegistryId" = "RoleRegistry"."Id" (by name, many to zero or one, "RoleRegistryPermissionVersion" not readable by dynamic SQL, "RoleRegistry" not readable by dynamic SQL)
"RoleRegistryPermissionVersion"."RoleRegistryPermissionId" = "RoleRegistryPermission"."Id" (declared, many to zero or one, "RoleRegistryPermissionVersion" not readable by dynamic SQL, "RoleRegistryPermission" not readable by dynamic SQL)
```

The diagram of the RoleRegistryPermissionVersion table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    PermissionSpecification {
        int Id PK
    }
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    RoleRegistryPermission["RoleRegistryPermission (not readable by dynamic SQL)"] {
        int Id PK
    }
    RoleRegistryPermissionVersion["RoleRegistryPermissionVersion (not readable by dynamic SQL)"] {
        int Id PK
        int RoleRegistryPermissionId FK
        int RoleRegistryId
        int PermissionSpecificationId
    }
    RoleRegistryPermissionVersion }o..o| PermissionSpecification : "PermissionSpecificationId = Id, by name, not readable by dynamic SQL"
    RoleRegistryPermissionVersion }o..o| RoleRegistry : "RoleRegistryId = Id, by name, not readable by dynamic SQL"
    RoleRegistryPermissionVersion }o--o| RoleRegistryPermission : "RoleRegistryPermissionId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RoleRegistry", "RoleRegistryPermission", "RoleRegistryPermissionVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## RoleRegistryPermissionVersion code

The RoleRegistryPermissionVersion table is mapped by the class `Jube.Data.Poco.RoleRegistryPermissionVersion` in `Jube.Data/Poco/RoleRegistryPermissionVersion.cs`.
