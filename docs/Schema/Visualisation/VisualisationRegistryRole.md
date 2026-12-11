---
layout: default
title: VisualisationRegistryRole
parent: Visualisation Tables
grand_parent: Database Schema
generated: schema-constitution
---

# VisualisationRegistryRole

Grants one role sight of one VisualisationRegistry, and so of all of its tiles and parameters, which carry no grants of their own. This is an allow-list and not a restriction list: a VisualisationRegistry with no row here for a live role is visible to nobody but a user of the landlord tenant, who can then grant a role to it. Joins VisualisationRegistry by VisualisationRegistryGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.

The VisualisationRegistryRole table is in the Visualisation area of the database schema and has 11 columns.

Dynamic SQL may read the VisualisationRegistryRole table.

## VisualisationRegistryRole columns

```sql
CREATE TABLE "VisualisationRegistryRole" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid,
    "VisualisationRegistryGuid" uuid,
    "RoleRegistryGuid" uuid,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "ImportId" integer,
    CONSTRAINT "PK_VisualisationRegistryRole" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "VisualisationRegistryRole" IS 'Grants one role sight of one VisualisationRegistry, and so of all of its tiles and parameters, which carry no grants of their own. This is an allow-list and not a restriction list: a VisualisationRegistry with no row here for a live role is visible to nobody but a user of the landlord tenant, who can then grant a role to it. Joins VisualisationRegistry by VisualisationRegistryGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.';
```

## VisualisationRegistryRole indexes

```sql
CREATE INDEX "IX_VisualisationRegistryRole_VisualisationRegistryGuid_RoleRegi" ON "VisualisationRegistryRole" USING btree ("VisualisationRegistryGuid", "RoleRegistryGuid");
CREATE UNIQUE INDEX "UX_VisualisationRegistryRole_Grant" ON "VisualisationRegistryRole" USING btree ("VisualisationRegistryGuid", "RoleRegistryGuid") WHERE COALESCE("Deleted", 0) = 0;
```

## VisualisationRegistryRole relationships

The VisualisationRegistryRole table joins to these tables:

```text
"VisualisationRegistryRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
```

The VisualisationRegistryRole table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"RoleRegistry"."Guid" = "VisualisationRegistryRole"."RoleRegistryGuid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"VisualisationRegistryRole"."VisualisationRegistryGuid" = "VisualisationRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the VisualisationRegistryRole table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Import {
        int Id PK
    }
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"] {
        uuid Guid
    }
    VisualisationRegistry {
        uuid Guid
    }
    VisualisationRegistryRole {
        bigint Id PK
        uuid VisualisationRegistryGuid
        uuid RoleRegistryGuid
        int ImportId
    }
    RoleRegistry }o..o{ VisualisationRegistryRole : "Guid = RoleRegistryGuid, mapped in code, direction unknown, not readable by dynamic SQL"
    VisualisationRegistryRole }o..o| Import : "ImportId = Id, by name"
    VisualisationRegistryRole }o..o{ VisualisationRegistry : "VisualisationRegistryGuid = Guid, mapped in code, direction unknown"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RoleRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## VisualisationRegistryRole code

The VisualisationRegistryRole table is mapped by the class `Jube.Data.Poco.VisualisationRegistryRole` in `Jube.Data/Poco/VisualisationRegistryRole.cs`.
