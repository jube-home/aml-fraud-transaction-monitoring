---
layout: default
title: EntityAnalysisModelRole
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelRole

Grants one role sight of one EntityAnalysisModel. This is an allow-list and not a restriction list: a EntityAnalysisModel with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins EntityAnalysisModel by EntityAnalysisModelGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.

The EntityAnalysisModelRole table is in the Models area of the database schema and has 11 columns.

Dynamic SQL may read the EntityAnalysisModelRole table.

## EntityAnalysisModelRole columns

```sql
CREATE TABLE "EntityAnalysisModelRole" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid,
    "EntityAnalysisModelGuid" uuid,
    "RoleRegistryGuid" uuid,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "ImportId" integer,
    CONSTRAINT "PK_EntityAnalysisModelRole" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelRole" IS 'Grants one role sight of one EntityAnalysisModel. This is an allow-list and not a restriction list: a EntityAnalysisModel with no row here is visible to nobody, because every query that reads it requires a matching row for a role the caller holds. Joins EntityAnalysisModel by EntityAnalysisModelGuid and RoleRegistry by RoleRegistryGuid, both on Guid rather than on Id, so that a configuration export carries the grant with it.';
```

## EntityAnalysisModelRole indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelRole_EntityAnalysisModelGuid_RoleRegistry" ON "EntityAnalysisModelRole" USING btree ("EntityAnalysisModelGuid", "RoleRegistryGuid");
CREATE UNIQUE INDEX "UX_EntityAnalysisModelRole_Grant" ON "EntityAnalysisModelRole" USING btree ("EntityAnalysisModelGuid", "RoleRegistryGuid") WHERE COALESCE("Deleted", 0) = 0;
```

## EntityAnalysisModelRole relationships

The EntityAnalysisModelRole table joins to these tables:

```text
"EntityAnalysisModelRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
```

The EntityAnalysisModelRole table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"EntityAnalysisModelRole"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisModelRole table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        uuid Guid
    }
    EntityAnalysisModelRole {
        bigint Id PK
        uuid EntityAnalysisModelGuid
        uuid RoleRegistryGuid
        int ImportId
    }
    Import {
        int Id PK
    }
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"] {
        uuid Guid
    }
    EntityAnalysisModelRole }o..o{ EntityAnalysisModel : "EntityAnalysisModelGuid = Guid, mapped in code, direction unknown"
    EntityAnalysisModelRole }o..o| Import : "ImportId = Id, by name"
    EntityAnalysisModelRole }o..o{ RoleRegistry : "RoleRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RoleRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelRole code

The EntityAnalysisModelRole table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelRole` in `Jube.Data/Poco/EntityAnalysisModelRole.cs`.
