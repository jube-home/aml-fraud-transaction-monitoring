---
layout: default
title: RoleRegistry
parent: Security and Tenancy Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RoleRegistry

A role within a tenant. Users are assigned a role by UserRegistry.RoleRegistryGuid, the role is granted permissions through RoleRegistryPermission, and it is given sight of individual case workflow objects through the tables whose names end in Role.

The RoleRegistry table is in the Security and Tenancy area of the database schema and has 17 columns.

Dynamic SQL may not read the RoleRegistry table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RoleRegistry columns

```sql
CREATE TABLE "RoleRegistry" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Name" text,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "DeletedDate" text,
    "DeletedUser" text,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "Version" integer,
    "TenantRegistryId" integer,
    "Guid" uuid,
    "ImportId" integer,
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Role Registry is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    "DefaultTemplateGuid" uuid,
    -- The Guid of the DefaultRoleRegistry template this role was copied from, or adopted as, when the default security roles were provisioned or reset. Non-null means the role is a default role of the platform and says which one, even after the role has been renamed; NULL means a person created it. Never changed by editing the role and never shown in the form.
    CONSTRAINT "PK_RoleRegistry" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_RoleRegistry_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "RoleRegistry" IS 'A role within a tenant. Users are assigned a role by UserRegistry.RoleRegistryGuid, the role is granted permissions through RoleRegistryPermission, and it is given sight of individual case workflow objects through the tables whose names end in Role.';
```

## RoleRegistry indexes

```sql
CREATE INDEX "IX_RoleRegistry_Guid" ON "RoleRegistry" USING btree ("Guid");
CREATE INDEX "IX_RoleRegistry_ImportId" ON "RoleRegistry" USING btree ("ImportId");
```

## RoleRegistry relationships

The RoleRegistry table joins to these tables:

```text
"RoleRegistry"."ImportId" = "Import"."Id" (declared, many to zero or one, "RoleRegistry" not readable by dynamic SQL)
"RoleRegistry"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "RoleRegistry" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the RoleRegistry table:

```text
"RoleRegistryPermission"."RoleRegistryId" = "RoleRegistry"."Id" (declared, many to zero or one, "RoleRegistryPermission" not readable by dynamic SQL, "RoleRegistry" not readable by dynamic SQL)
"RoleRegistryPermissionVersion"."RoleRegistryId" = "RoleRegistry"."Id" (by name, many to zero or one, "RoleRegistryPermissionVersion" not readable by dynamic SQL, "RoleRegistry" not readable by dynamic SQL)
"RoleRegistryVersion"."RoleRegistryId" = "RoleRegistry"."Id" (declared, many to zero or one, "RoleRegistryVersion" not readable by dynamic SQL, "RoleRegistry" not readable by dynamic SQL)
```

The RoleRegistry table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowActionRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowDisplayRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowFilterRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowFormRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowMacroRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowStatusRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"CaseWorkflowXPathRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"EntityAnalysisModelRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"GraphRegistryRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "GraphRegistryRole" not readable by dynamic SQL, "RoleRegistry" not readable by dynamic SQL)
"RoleRegistry"."Guid" = "UserRegistry"."RoleRegistryGuid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL, "UserRegistry" not readable by dynamic SQL)
"RoleRegistry"."Guid" = "VisualisationRegistryRole"."RoleRegistryGuid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
```

The diagram of the RoleRegistry table shows it with 8 of the 17 tables it is directly related to, those joined by a declared foreign key first and then in name order. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflowActionRole {
        uuid RoleRegistryGuid
    }
    CaseWorkflowDisplayRole {
        uuid RoleRegistryGuid
    }
    CaseWorkflowFilterRole {
        uuid RoleRegistryGuid
    }
    CaseWorkflowFormRole {
        uuid RoleRegistryGuid
    }
    CaseWorkflowMacroRole {
        uuid RoleRegistryGuid
    }
    Import {
        int Id PK
    }
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"] {
        int Id PK
        uuid Guid
        int ImportId FK
    }
    RoleRegistryPermission["RoleRegistryPermission (not readable by dynamic SQL)"] {
        int RoleRegistryId FK
    }
    RoleRegistryVersion["RoleRegistryVersion (not readable by dynamic SQL)"] {
        int RoleRegistryId FK
    }
    CaseWorkflowActionRole }o..o{ RoleRegistry : "RoleRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowDisplayRole }o..o{ RoleRegistry : "RoleRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowFilterRole }o..o{ RoleRegistry : "RoleRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowFormRole }o..o{ RoleRegistry : "RoleRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowMacroRole }o..o{ RoleRegistry : "RoleRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
    RoleRegistry }o--o| Import : "ImportId = Id, declared, not readable by dynamic SQL"
    RoleRegistryPermission }o--o| RoleRegistry : "RoleRegistryId = Id, declared, not readable by dynamic SQL"
    RoleRegistryVersion }o--o| RoleRegistry : "RoleRegistryId = Id, declared, not readable by dynamic SQL"
```

The diagram does not draw the other 9 related tables of the RoleRegistry table. Every one of them is in the join lists above.

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RoleRegistry", "RoleRegistryPermission", "RoleRegistryVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## RoleRegistry code

The RoleRegistry table is mapped by the class `Jube.Data.Poco.RoleRegistry` in `Jube.Data/Poco/RoleRegistry.cs`.
