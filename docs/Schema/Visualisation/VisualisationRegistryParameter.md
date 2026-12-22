---
layout: default
title: VisualisationRegistryParameter
parent: Visualisation Tables
grand_parent: Database Schema
generated: schema-constitution
---

# VisualisationRegistryParameter

A parameter a dashboard prompts for, with its datatype, default and whether it is required.

The VisualisationRegistryParameter table is in the Visualisation area of the database schema and has 20 columns.

Dynamic SQL may read the VisualisationRegistryParameter table.

## VisualisationRegistryParameter columns

```sql
CREATE TABLE "VisualisationRegistryParameter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "ImportId" integer,
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Visualisation Registry Parameter is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    CONSTRAINT "PK_VisualisationRegistryParameter" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_VisualisationRegistryParameter_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id"),
    CONSTRAINT "FK_VisualisationRegistryParameter_VisualisationRegistryId_Visua" FOREIGN KEY ("VisualisationRegistryId") REFERENCES "VisualisationRegistry" ("Id")
);
COMMENT ON TABLE "VisualisationRegistryParameter" IS 'A parameter a dashboard prompts for, with its datatype, default and whether it is required.';
```

## VisualisationRegistryParameter indexes

```sql
CREATE INDEX "IX_VisualisationRegistryParameter_Guid" ON "VisualisationRegistryParameter" USING btree ("Guid");
CREATE INDEX "IX_VisualisationRegistryParameter_ImportId" ON "VisualisationRegistryParameter" USING btree ("ImportId");
CREATE INDEX "IX_VisualisationRegistryParameter_VisualisationRegistryId" ON "VisualisationRegistryParameter" USING btree ("VisualisationRegistryId");
CREATE UNIQUE INDEX "UX_VisualisationRegistryParameter_VisualisationRegistryId_Name" ON "VisualisationRegistryParameter" USING btree ("VisualisationRegistryId", (lower("Name"))) WHERE COALESCE("Deleted", 0) = 0;
```

## VisualisationRegistryParameter relationships

The VisualisationRegistryParameter table joins to these tables:

```text
"VisualisationRegistryParameter"."ImportId" = "Import"."Id" (declared, many to zero or one)
"VisualisationRegistryParameter"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (declared, many to zero or one)
```

These tables join to the VisualisationRegistryParameter table:

```text
"VisualisationRegistryDatasourceExecutionLogParameter"."VisualisationRegistryParameterId" = "VisualisationRegistryParameter"."Id" (declared, many to zero or one)
"VisualisationRegistryParameterVersion"."VisualisationRegistryParameterId" = "VisualisationRegistryParameter"."Id" (declared, many to zero or one)
```

The diagram of the VisualisationRegistryParameter table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Import {
        int Id PK
    }
    VisualisationRegistry {
        int Id PK
    }
    VisualisationRegistryDatasourceExecutionLogParameter {
        int VisualisationRegistryParameterId FK
    }
    VisualisationRegistryParameter {
        int Id PK
        int VisualisationRegistryId FK
        int ImportId FK
    }
    VisualisationRegistryParameterVersion {
        int VisualisationRegistryParameterId FK
    }
    VisualisationRegistryDatasourceExecutionLogParameter }o--o| VisualisationRegistryParameter : "VisualisationRegistryParameterId = Id, declared"
    VisualisationRegistryParameter }o--o| Import : "ImportId = Id, declared"
    VisualisationRegistryParameter }o--o| VisualisationRegistry : "VisualisationRegistryId = Id, declared"
    VisualisationRegistryParameterVersion }o--o| VisualisationRegistryParameter : "VisualisationRegistryParameterId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## VisualisationRegistryParameter code

The VisualisationRegistryParameter table is mapped by the class `Jube.Data.Poco.VisualisationRegistryParameter` in `Jube.Data/Poco/VisualisationRegistryParameter.cs`.
