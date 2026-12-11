---
layout: default
title: DefaultRoleRegistry
parent: Other Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DefaultRoleRegistry

A template of a security role the platform ships: the product copy of a RoleRegistry that is copied into a tenant when its administrator provisions the default security roles. Global, so it holds no tenant, and written only when the database is migrated. Its permissions are in DefaultRoleRegistryPermission. A copy into a tenant carries the Guid of its template in RoleRegistry.DefaultTemplateGuid, and that marker is what says which default role it is, even after the role has been renamed. A role has no type of its own: the Key of its template is the type.

The DefaultRoleRegistry table is in the Other area of the database schema and has 12 columns.

Dynamic SQL may not read the DefaultRoleRegistry table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## DefaultRoleRegistry columns

```sql
CREATE TABLE "DefaultRoleRegistry" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The stable identity of the template, the same on every install: the md5 of the template table name and Key as a Guid, written as a literal in the seed.
    "Key" character varying(200) NOT NULL,
    -- A readable name that never changes, such as CaseAnalyst. The stem of the localisation resource keys Key.Name and Key.Description.
    "Name" character varying(255) NOT NULL,
    -- The name the copy takes in a tenant, never localised: the process engine matches the candidate groups of a process task against the name of a role, so the name is an identifier. Matched without regard to case when a tenant already has a role of that name, which is then adopted instead of copied.
    "Description" character varying(500),
    -- The English description the copy takes when no localised description applies. Up to 500 characters.
    "EveryPermission" smallint DEFAULT (0) NOT NULL,
    -- 1 when the role holds every live permission specification at the moment of the copy, so a permission added later needs no change to the template, and the role has no rows in DefaultRoleRegistryPermission. 0 when the permissions are the rows of DefaultRoleRegistryPermission. Only the Administrator template is 1.
    "SortOrder" integer DEFAULT (0) NOT NULL,
    -- The order the templates are listed and copied in, ascending.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the template row was written by the migration.
    "CreatedUser" character varying(255) NOT NULL,
    -- Always Administrator: templates are product data.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the template is shipped, 1 once it has been withdrawn. A withdrawn template is not copied.
    "DeletedDate" timestamp without time zone,
    -- When the template was withdrawn, in UTC.
    "DeletedUser" character varying(255),
    -- Who withdrew the template.
    CONSTRAINT "PK_DefaultRoleRegistry" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "DefaultRoleRegistry" IS 'A template of a security role the platform ships: the product copy of a RoleRegistry that is copied into a tenant when its administrator provisions the default security roles. Global, so it holds no tenant, and written only when the database is migrated. Its permissions are in DefaultRoleRegistryPermission. A copy into a tenant carries the Guid of its template in RoleRegistry.DefaultTemplateGuid, and that marker is what says which default role it is, even after the role has been renamed. A role has no type of its own: the Key of its template is the type.';
```

## DefaultRoleRegistry indexes

```sql
CREATE UNIQUE INDEX "UX_DefaultRoleRegistry_Guid" ON "DefaultRoleRegistry" USING btree ("Guid");
CREATE UNIQUE INDEX "UX_DefaultRoleRegistry_Key" ON "DefaultRoleRegistry" USING btree ("Key");
```

## DefaultRoleRegistry relationships

These tables join to the DefaultRoleRegistry table:

```text
"DefaultRoleRegistryPermission"."DefaultRoleRegistryId" = "DefaultRoleRegistry"."Id" (declared, many to one, "DefaultRoleRegistryPermission" not readable by dynamic SQL, "DefaultRoleRegistry" not readable by dynamic SQL)
```

The diagram of the DefaultRoleRegistry table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    DefaultRoleRegistry["DefaultRoleRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    DefaultRoleRegistryPermission["DefaultRoleRegistryPermission (not readable by dynamic SQL)"] {
        int DefaultRoleRegistryId FK
    }
    DefaultRoleRegistryPermission }o--|| DefaultRoleRegistry : "DefaultRoleRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "DefaultRoleRegistry", "DefaultRoleRegistryPermission". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## DefaultRoleRegistry code

The DefaultRoleRegistry table is mapped by the class `Jube.Data.Poco.DefaultRoleRegistry` in `Jube.Data/Poco/DefaultRoleRegistry.cs`.
