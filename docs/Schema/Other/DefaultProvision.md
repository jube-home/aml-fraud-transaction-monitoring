---
layout: default
title: DefaultProvision
parent: Other Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DefaultProvision

The latch that proves a tenant has been given the default content of one area: one live row per tenant and area, written in the same transaction as the copy of the templates, so a tenant is provisioned at most once and the provisioning button becomes a reset afterwards. Also the record of who provisioned, when, and how many times the defaults have been reset. Tenant owned; the templates themselves are global and hold no tenant. Nothing is ever removed physically.

The DefaultProvision table is in the Other area of the database schema and has 15 columns.

Dynamic SQL may not read the DefaultProvision table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## DefaultProvision columns

```sql
CREATE TABLE "DefaultProvision" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The public identity of the row.
    "TenantRegistryId" integer NOT NULL,
    -- The tenant that was provisioned. Always the tenant of the session that pressed the button, never a value the client supplied.
    "DefaultAreaId" smallint NOT NULL,
    -- Enumeration (DefaultArea): 1 Visualisation, 2 Process, 3 Role, 4 WorkingCalendar. The family of default content the tenant was given.
    "ProvisionedDate" timestamp without time zone NOT NULL,
    -- UTC. When the templates of the area were first copied into the tenant.
    "ProvisionedUser" character varying(255) NOT NULL,
    -- The user who provisioned the area, or Administrator for the demonstration tenant.
    "ResetDate" timestamp without time zone,
    -- UTC. When the defaults of the area were last reset. Null until the first reset.
    "ResetUser" character varying(255),
    -- The user who last reset the area. Null until the first reset.
    "Generation" integer DEFAULT (0) NOT NULL,
    -- How many times the defaults of the area have been reset: 0 when only provisioned. Part of the Guid of every copied row, so a reset never reuses the Guid of a row it replaced.
    "Version" integer DEFAULT (1) NOT NULL,
    -- The number of the latest change made to the row, counting the provision as 1.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the row was written.
    "CreatedUser" character varying(255) NOT NULL,
    -- The user who wrote the row.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row.
    CONSTRAINT "PK_DefaultProvision" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_DefaultProvision_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "DefaultProvision" IS 'The latch that proves a tenant has been given the default content of one area: one live row per tenant and area, written in the same transaction as the copy of the templates, so a tenant is provisioned at most once and the provisioning button becomes a reset afterwards. Also the record of who provisioned, when, and how many times the defaults have been reset. Tenant owned; the templates themselves are global and hold no tenant. Nothing is ever removed physically.';
```

## DefaultProvision indexes

```sql
CREATE UNIQUE INDEX "UX_DefaultProvision_Guid" ON "DefaultProvision" USING btree ("Guid");
CREATE UNIQUE INDEX "UX_DefaultProvision_Tenant_Area" ON "DefaultProvision" USING btree ("TenantRegistryId", "DefaultAreaId") WHERE "Deleted" = 0;
```

## DefaultProvision relationships

The DefaultProvision table joins to these tables:

```text
"DefaultProvision"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "DefaultProvision" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the DefaultProvision table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    DefaultProvision["DefaultProvision (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    DefaultProvision }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "DefaultProvision", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## DefaultProvision code

The DefaultProvision table is mapped by the class `Jube.Data.Poco.DefaultProvision` in `Jube.Data/Poco/DefaultProvision.cs`.
