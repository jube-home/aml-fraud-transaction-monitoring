---
layout: default
title: RoleRegistryPermission
parent: Security and Tenancy Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RoleRegistryPermission

One permission granted to one role, referencing PermissionSpecification.

The RoleRegistryPermission table is in the Security and Tenancy area of the database schema and has 16 columns.

Dynamic SQL may not read the RoleRegistryPermission table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RoleRegistryPermission columns

```sql
CREATE TABLE "RoleRegistryPermission" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "RoleRegistryId" integer,
    "PermissionSpecificationId" integer,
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
    "Guid" uuid,
    "ImportId" integer,
    CONSTRAINT "PK_RoleRegistryPermission" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_RoleRegistryPermission_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id"),
    CONSTRAINT "FK_RoleRegistryPermission_PermissionSpecificationId_PermissionS" FOREIGN KEY ("PermissionSpecificationId") REFERENCES "PermissionSpecification" ("Id"),
    CONSTRAINT "FK_RoleRegistryPermission_RoleRegistryId_RoleRegistry_Id" FOREIGN KEY ("RoleRegistryId") REFERENCES "RoleRegistry" ("Id")
);
COMMENT ON TABLE "RoleRegistryPermission" IS 'One permission granted to one role, referencing PermissionSpecification.';
```

## RoleRegistryPermission indexes

```sql
CREATE INDEX "IX_RoleRegistryPermission_Guid" ON "RoleRegistryPermission" USING btree ("Guid");
CREATE INDEX "IX_RoleRegistryPermission_ImportId" ON "RoleRegistryPermission" USING btree ("ImportId");
CREATE INDEX "IX_RoleRegistryPermission_RoleRegistryId" ON "RoleRegistryPermission" USING btree ("RoleRegistryId");
```

## RoleRegistryPermission relationships

The RoleRegistryPermission table joins to these tables:

```text
"RoleRegistryPermission"."ImportId" = "Import"."Id" (declared, many to zero or one, "RoleRegistryPermission" not readable by dynamic SQL)
"RoleRegistryPermission"."PermissionSpecificationId" = "PermissionSpecification"."Id" (declared, many to zero or one, "RoleRegistryPermission" not readable by dynamic SQL)
"RoleRegistryPermission"."RoleRegistryId" = "RoleRegistry"."Id" (declared, many to zero or one, "RoleRegistryPermission" not readable by dynamic SQL, "RoleRegistry" not readable by dynamic SQL)
```

These tables join to the RoleRegistryPermission table:

```text
"RoleRegistryPermissionVersion"."RoleRegistryPermissionId" = "RoleRegistryPermission"."Id" (declared, many to zero or one, "RoleRegistryPermissionVersion" not readable by dynamic SQL, "RoleRegistryPermission" not readable by dynamic SQL)
```

The diagram of the RoleRegistryPermission table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Import {
        int Id PK
    }
    PermissionSpecification {
        int Id PK
    }
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    RoleRegistryPermission["RoleRegistryPermission (not readable by dynamic SQL)"] {
        int Id PK
        int RoleRegistryId FK
        int PermissionSpecificationId FK
        int ImportId FK
    }
    RoleRegistryPermissionVersion["RoleRegistryPermissionVersion (not readable by dynamic SQL)"] {
        int RoleRegistryPermissionId FK
    }
    RoleRegistryPermission }o--o| Import : "ImportId = Id, declared, not readable by dynamic SQL"
    RoleRegistryPermission }o--o| PermissionSpecification : "PermissionSpecificationId = Id, declared, not readable by dynamic SQL"
    RoleRegistryPermission }o--o| RoleRegistry : "RoleRegistryId = Id, declared, not readable by dynamic SQL"
    RoleRegistryPermissionVersion }o--o| RoleRegistryPermission : "RoleRegistryPermissionId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RoleRegistry", "RoleRegistryPermission", "RoleRegistryPermissionVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## RoleRegistryPermission code

The RoleRegistryPermission table is mapped by the class `Jube.Data.Poco.RoleRegistryPermission` in `Jube.Data/Poco/RoleRegistryPermission.cs`.
