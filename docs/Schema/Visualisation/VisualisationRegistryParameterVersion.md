---
layout: default
title: VisualisationRegistryParameterVersion
parent: Visualisation Tables
grand_parent: Database Schema
generated: schema-constitution
---

# VisualisationRegistryParameterVersion

Audit history for VisualisationRegistryParameter. On update the superseded VisualisationRegistryParameter row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. VisualisationRegistryParameterId points back at the live row. See VisualisationRegistryParameter for what the columns mean.

The VisualisationRegistryParameterVersion table is in the Visualisation area of the database schema and has 20 columns.

Dynamic SQL may read the VisualisationRegistryParameterVersion table.

## VisualisationRegistryParameterVersion columns

```sql
CREATE TABLE "VisualisationRegistryParameterVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "VisualisationRegistryParameterId" integer,
    "VisualisationRegistryId" integer,
    "Name" text,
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
    "DataTypeId" smallint,
    "DefaultValue" text,
    "Required" smallint,
    "Guid" uuid,
    "Description" character varying(500),
    -- The Description the Visualisation Registry Parameter carried at the moment this superseded version was copied out of the live row in VisualisationRegistryParameter.
    CONSTRAINT "PK_VisualisationRegistryParameterVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_VisualisationRegistryParameterVersion_VisualisationRegistryP" FOREIGN KEY ("VisualisationRegistryParameterId") REFERENCES "VisualisationRegistryParameter" ("Id")
);
COMMENT ON TABLE "VisualisationRegistryParameterVersion" IS 'Audit history for VisualisationRegistryParameter. On update the superseded VisualisationRegistryParameter row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. VisualisationRegistryParameterId points back at the live row. See VisualisationRegistryParameter for what the columns mean.';
```

## VisualisationRegistryParameterVersion indexes

The VisualisationRegistryParameterVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## VisualisationRegistryParameterVersion relationships

The VisualisationRegistryParameterVersion table joins to these tables:

```text
"VisualisationRegistryParameterVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
"VisualisationRegistryParameterVersion"."VisualisationRegistryParameterId" = "VisualisationRegistryParameter"."Id" (declared, many to zero or one)
```

The diagram of the VisualisationRegistryParameterVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    VisualisationRegistry {
        int Id PK
    }
    VisualisationRegistryParameter {
        int Id PK
    }
    VisualisationRegistryParameterVersion {
        int Id PK
        int VisualisationRegistryParameterId FK
        int VisualisationRegistryId
    }
    VisualisationRegistryParameterVersion }o..o| VisualisationRegistry : "VisualisationRegistryId = Id, by name"
    VisualisationRegistryParameterVersion }o--o| VisualisationRegistryParameter : "VisualisationRegistryParameterId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## VisualisationRegistryParameterVersion code

The VisualisationRegistryParameterVersion table is mapped by the class `Jube.Data.Poco.VisualisationRegistryParameterVersion` in `Jube.Data/Poco/VisualisationRegistryParameterVersion.cs`.
