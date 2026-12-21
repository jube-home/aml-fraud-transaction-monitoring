---
layout: default
title: DefaultRoleRegistryPermission
parent: Other Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DefaultRoleRegistryPermission

One permission granted by a template role, copied into RoleRegistryPermission with the role. Global, written only when the database is migrated. The template that holds every permission has no rows here.

The DefaultRoleRegistryPermission table is in the Other area of the database schema and has 8 columns.

Dynamic SQL may not read the DefaultRoleRegistryPermission table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## DefaultRoleRegistryPermission columns

```sql
CREATE TABLE "DefaultRoleRegistryPermission" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "DefaultRoleRegistryId" integer NOT NULL,
    -- The template role that grants the permission.
    "PermissionSpecificationId" integer NOT NULL,
    -- The permission granted, the number of a PermissionSpecification. Never one of the deleted permissions 27, 41, 42 and 43, which have no effect.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the template row was written by the migration.
    "CreatedUser" character varying(255) NOT NULL,
    -- Always Administrator: templates are product data.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the grant is shipped, 1 once it has been withdrawn.
    "DeletedDate" timestamp without time zone,
    -- When the grant was withdrawn, in UTC.
    "DeletedUser" character varying(255),
    -- Who withdrew the grant.
    CONSTRAINT "PK_DefaultRoleRegistryPermission" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_DefaultRoleRegistryPermission_DefaultRoleRegistryId" FOREIGN KEY ("DefaultRoleRegistryId") REFERENCES "DefaultRoleRegistry" ("Id"),
    CONSTRAINT "FK_DefaultRoleRegistryPermission_PermissionSpecificationId" FOREIGN KEY ("PermissionSpecificationId") REFERENCES "PermissionSpecification" ("Id")
);
COMMENT ON TABLE "DefaultRoleRegistryPermission" IS 'One permission granted by a template role, copied into RoleRegistryPermission with the role. Global, written only when the database is migrated. The template that holds every permission has no rows here.';
```

## DefaultRoleRegistryPermission indexes

```sql
CREATE UNIQUE INDEX "UX_DefaultRoleRegistryPermission_Role_Permission" ON "DefaultRoleRegistryPermission" USING btree ("DefaultRoleRegistryId", "PermissionSpecificationId");
```

## DefaultRoleRegistryPermission relationships

The DefaultRoleRegistryPermission table joins to these tables:

```text
"DefaultRoleRegistryPermission"."DefaultRoleRegistryId" = "DefaultRoleRegistry"."Id" (declared, many to one, "DefaultRoleRegistryPermission" not readable by dynamic SQL, "DefaultRoleRegistry" not readable by dynamic SQL)
"DefaultRoleRegistryPermission"."PermissionSpecificationId" = "PermissionSpecification"."Id" (declared, many to one, "DefaultRoleRegistryPermission" not readable by dynamic SQL)
```

The diagram of the DefaultRoleRegistryPermission table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    DefaultRoleRegistry["DefaultRoleRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    DefaultRoleRegistryPermission["DefaultRoleRegistryPermission (not readable by dynamic SQL)"] {
        int Id PK
        int DefaultRoleRegistryId FK
        int PermissionSpecificationId FK
    }
    PermissionSpecification {
        int Id PK
    }
    DefaultRoleRegistryPermission }o--|| DefaultRoleRegistry : "DefaultRoleRegistryId = Id, declared, not readable by dynamic SQL"
    DefaultRoleRegistryPermission }o--|| PermissionSpecification : "PermissionSpecificationId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "DefaultRoleRegistry", "DefaultRoleRegistryPermission". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## DefaultRoleRegistryPermission code

The DefaultRoleRegistryPermission table is mapped by the class `Jube.Data.Poco.DefaultRoleRegistryPermission` in `Jube.Data/Poco/DefaultRoleRegistryPermission.cs`.
