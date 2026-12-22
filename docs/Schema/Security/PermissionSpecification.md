---
layout: default
title: PermissionSpecification
parent: Security and Tenancy Tables
grand_parent: Database Schema
generated: schema-constitution
---

# PermissionSpecification

The catalogue of permissions in the system, one row per permission. A role grants permissions by referencing these through RoleRegistryPermission.

The PermissionSpecification table is in the Security and Tenancy area of the database schema and has 2 columns.

Dynamic SQL may read the PermissionSpecification table.

## PermissionSpecification columns

```sql
CREATE TABLE "PermissionSpecification" (
    "Id" integer NOT NULL,
    "Name" text,
    CONSTRAINT "PK_PermissionSpecification" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "PermissionSpecification" IS 'The catalogue of permissions in the system, one row per permission. A role grants permissions by referencing these through RoleRegistryPermission.';
```

## PermissionSpecification indexes

The PermissionSpecification table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## PermissionSpecification relationships

These tables join to the PermissionSpecification table:

```text
"DefaultRoleRegistryPermission"."PermissionSpecificationId" = "PermissionSpecification"."Id" (declared, many to one, "DefaultRoleRegistryPermission" not readable by dynamic SQL)
"RoleRegistryPermission"."PermissionSpecificationId" = "PermissionSpecification"."Id" (declared, many to zero or one, "RoleRegistryPermission" not readable by dynamic SQL)
"RoleRegistryPermissionVersion"."PermissionSpecificationId" = "PermissionSpecification"."Id" (by name, many to zero or one, "RoleRegistryPermissionVersion" not readable by dynamic SQL)
```

The diagram of the PermissionSpecification table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    DefaultRoleRegistryPermission["DefaultRoleRegistryPermission (not readable by dynamic SQL)"] {
        int PermissionSpecificationId FK
    }
    PermissionSpecification {
        int Id PK
    }
    RoleRegistryPermission["RoleRegistryPermission (not readable by dynamic SQL)"] {
        int PermissionSpecificationId FK
    }
    RoleRegistryPermissionVersion["RoleRegistryPermissionVersion (not readable by dynamic SQL)"] {
        int PermissionSpecificationId
    }
    DefaultRoleRegistryPermission }o--|| PermissionSpecification : "PermissionSpecificationId = Id, declared, not readable by dynamic SQL"
    RoleRegistryPermission }o--o| PermissionSpecification : "PermissionSpecificationId = Id, declared, not readable by dynamic SQL"
    RoleRegistryPermissionVersion }o..o| PermissionSpecification : "PermissionSpecificationId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "DefaultRoleRegistryPermission", "RoleRegistryPermission", "RoleRegistryPermissionVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## PermissionSpecification code

The PermissionSpecification table is mapped by the class `Jube.Data.Poco.PermissionSpecification` in `Jube.Data/Poco/PermissionSpecification.cs`.
