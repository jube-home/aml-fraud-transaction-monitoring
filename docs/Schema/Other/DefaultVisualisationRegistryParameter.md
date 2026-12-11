---
layout: default
title: DefaultVisualisationRegistryParameter
parent: Other Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DefaultVisualisationRegistryParameter

A parameter a template dashboard prompts for, copied into VisualisationRegistryParameter with the dashboard. Global, written only when the database is migrated.

The DefaultVisualisationRegistryParameter table is in the Other area of the database schema and has 14 columns.

Dynamic SQL may not read the DefaultVisualisationRegistryParameter table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## DefaultVisualisationRegistryParameter columns

```sql
CREATE TABLE "DefaultVisualisationRegistryParameter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The stable identity of the template, the same on every install.
    "DefaultVisualisationRegistryId" integer NOT NULL,
    -- The template dashboard the parameter belongs to.
    "Key" character varying(200) NOT NULL,
    -- A readable dotted path that begins with the Key of the template dashboard, such as Cases.Registers.From.
    "Name" text NOT NULL,
    -- The parameter name, which is the token the SQL of the datasources binds, such as From. Never localised, because translating it would break the SQL.
    "Description" character varying(500),
    -- The English description of what the parameter is for. Up to 500 characters.
    "DataTypeId" smallint NOT NULL,
    -- The data type of the parameter. See VisualisationRegistryParameter.DataTypeId.
    "DefaultValue" text,
    -- The value the parameter takes when the user supplies none. Null when it has none.
    "Required" smallint DEFAULT (0) NOT NULL,
    -- 1 when the dashboard cannot run without a value, 0 when it can.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the template row was written by the migration.
    "CreatedUser" character varying(255) NOT NULL,
    -- Always Administrator: templates are product data.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the template is shipped, 1 once it has been withdrawn.
    "DeletedDate" timestamp without time zone,
    -- When the template was withdrawn, in UTC.
    "DeletedUser" character varying(255),
    -- Who withdrew the template.
    CONSTRAINT "PK_DefaultVisualisationRegistryParameter" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_DefaultVisualisationRegistryParameter_DefaultVisualisationRe" FOREIGN KEY ("DefaultVisualisationRegistryId") REFERENCES "DefaultVisualisationRegistry" ("Id")
);
COMMENT ON TABLE "DefaultVisualisationRegistryParameter" IS 'A parameter a template dashboard prompts for, copied into VisualisationRegistryParameter with the dashboard. Global, written only when the database is migrated.';
```

## DefaultVisualisationRegistryParameter indexes

```sql
CREATE INDEX "IX_DefaultVisualisationRegistryParameter_RegistryId" ON "DefaultVisualisationRegistryParameter" USING btree ("DefaultVisualisationRegistryId");
CREATE UNIQUE INDEX "UX_DefaultVisualisationRegistryParameter_Guid" ON "DefaultVisualisationRegistryParameter" USING btree ("Guid");
CREATE UNIQUE INDEX "UX_DefaultVisualisationRegistryParameter_Key" ON "DefaultVisualisationRegistryParameter" USING btree ("Key");
```

## DefaultVisualisationRegistryParameter relationships

The DefaultVisualisationRegistryParameter table joins to these tables:

```text
"DefaultVisualisationRegistryParameter"."DefaultVisualisationRegistryId" = "DefaultVisualisationRegistry"."Id" (declared, many to one, "DefaultVisualisationRegistryParameter" not readable by dynamic SQL, "DefaultVisualisationRegistry" not readable by dynamic SQL)
```

The diagram of the DefaultVisualisationRegistryParameter table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    DefaultVisualisationRegistry["DefaultVisualisationRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    DefaultVisualisationRegistryParameter["DefaultVisualisationRegistryParameter (not readable by dynamic SQL)"] {
        int Id PK
        int DefaultVisualisationRegistryId FK
    }
    DefaultVisualisationRegistryParameter }o--|| DefaultVisualisationRegistry : "DefaultVisualisationRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "DefaultVisualisationRegistry", "DefaultVisualisationRegistryParameter". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## DefaultVisualisationRegistryParameter code

The DefaultVisualisationRegistryParameter table is mapped by the class `Jube.Data.Poco.DefaultVisualisationRegistryParameter` in `Jube.Data/Poco/DefaultVisualisationRegistryParameter.cs`.
