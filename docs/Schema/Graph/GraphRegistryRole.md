---
layout: default
title: GraphRegistryRole
parent: Graph Tables
grand_parent: Database Schema
generated: schema-constitution
---

# GraphRegistryRole

Role grants on a GraphRegistry: which roles may see it in the directory, on a case, and may see its restricted edges.

The GraphRegistryRole table is in the Graph area of the database schema and has 11 columns.

Dynamic SQL may not read the GraphRegistryRole table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## GraphRegistryRole columns

```sql
CREATE TABLE "GraphRegistryRole" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "GraphRegistryGuid" uuid,
    -- The registry granted, matching Guid on GraphRegistry.
    "Guid" uuid,
    "RoleRegistryGuid" uuid,
    -- The role granted, matching Guid on RoleRegistry.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "ImportId" integer,
    -- The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
    CONSTRAINT "PK_GraphRegistryRole" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "GraphRegistryRole" IS 'Role grants on a GraphRegistry: which roles may see it in the directory, on a case, and may see its restricted edges.';
```

## GraphRegistryRole indexes

```sql
CREATE INDEX "IX_GraphRegistryRole_GraphRegistryGuid_Deleted" ON "GraphRegistryRole" USING btree ("GraphRegistryGuid", "Deleted");
```

## GraphRegistryRole relationships

The GraphRegistryRole table joins to these tables:

```text
"GraphRegistryRole"."ImportId" = "Import"."Id" (by name, many to zero or one, "GraphRegistryRole" not readable by dynamic SQL)
```

The GraphRegistryRole table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"GraphRegistryRole"."GraphRegistryGuid" = "GraphRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "GraphRegistryRole" not readable by dynamic SQL)
"GraphRegistryRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "GraphRegistryRole" not readable by dynamic SQL, "RoleRegistry" not readable by dynamic SQL)
```

The diagram of the GraphRegistryRole table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    GraphRegistry {
        uuid Guid
    }
    GraphRegistryRole["GraphRegistryRole (not readable by dynamic SQL)"] {
        int Id PK
        uuid GraphRegistryGuid
        uuid RoleRegistryGuid
        int ImportId
    }
    Import {
        int Id PK
    }
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"] {
        uuid Guid
    }
    GraphRegistryRole }o..o{ GraphRegistry : "GraphRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
    GraphRegistryRole }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    GraphRegistryRole }o..o{ RoleRegistry : "RoleRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "GraphRegistryRole", "RoleRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## GraphRegistryRole code

The GraphRegistryRole table is mapped by the class `Jube.Data.Poco.GraphRegistryRole` in `Jube.Data/Poco/GraphRegistryRole.cs`.
