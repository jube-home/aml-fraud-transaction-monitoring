---
layout: default
title: Export
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# Export

One configuration export, holding the exported bytes and their encrypted form, with the error if it failed.

The Export table is in the Platform area of the database schema and has 11 columns.

Dynamic SQL may read the Export table.

## Export columns

```sql
CREATE TABLE "Export" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer,
    "Guid" uuid,
    "Bytes" bytea,
    "EncryptedBytes" bytea,
    "InError" smallint,
    "ErrorStack" text,
    "CreatedUser" text,
    "CreatedDate" timestamp without time zone,
    "CompletedDate" timestamp without time zone,
    "Version" integer,
    CONSTRAINT "PK_Export" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Export_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "Export" IS 'One configuration export, holding the exported bytes and their encrypted form, with the error if it failed.';
```

## Export indexes

```sql
CREATE INDEX "IX_Export_Guid" ON "Export" USING btree ("Guid");
```

## Export relationships

The Export table joins to these tables:

```text
"Export"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the Export table:

```text
"PreservationOperation"."ExportId" = "Export"."Id" (by name, many to zero or one, "PreservationOperation" not readable by dynamic SQL)
```

The diagram of the Export table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Export {
        int Id PK
        int TenantRegistryId FK
    }
    PreservationOperation["PreservationOperation (not readable by dynamic SQL)"] {
        int ExportId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    Export }o--o| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    PreservationOperation }o..o| Export : "ExportId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "PreservationOperation", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## Export code

The Export table is mapped by the class `Jube.Data.Poco.Export` in `Jube.Data/Poco/Export.cs`.
