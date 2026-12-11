---
layout: default
title: EntityApproval
parent: Governance Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityApproval

The EntityApproval table has no description on its mapped class.

The EntityApproval table is in the Governance area of the database schema and has 20 columns.

Dynamic SQL may read the EntityApproval table.

## EntityApproval columns

```sql
CREATE TABLE "EntityApproval" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer,
    "EntityApprovalKindId" integer,
    "EntityId" integer,
    "EntityVersion" integer,
    "StateId" integer,
    "Note" text,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Guid" uuid,
    "ReturnedDate" timestamp without time zone,
    "ReturnedUser" text,
    "ReturnedNote" text,
    "ReturnKindId" integer,
    "CarriedForwardFromVersion" integer,
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user or process that swept it.
    "ImportId" integer,
    -- The Preservation import that logically deleted the approval as the first step of replacing the tenant's approval history, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
    "RequiredApprovals" integer,
    -- How many approvals by different people this version needed when the decision was recorded, taken from the model's approval requirement for the kind of record. The version is in effect once that many people have approved it, so a later change to the requirement never withdraws or grants a version that was already decided. 0 marks the row written when a change was saved under a requirement of no approval. Null on a row written before the requirement was recorded, which is read as 1.
    CONSTRAINT "PK_EntityApproval" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityApproval_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
```

## EntityApproval indexes

```sql
CREATE UNIQUE INDEX "IX_EntityApproval_Entity" ON "EntityApproval" USING btree ("EntityApprovalKindId", "EntityId", "EntityVersion", "CreatedUser") WHERE "Deleted" = 0;
CREATE INDEX "IX_EntityApproval_TenantId" ON "EntityApproval" USING btree ("TenantRegistryId", "Id");
CREATE INDEX "IX_EntityApproval_TenantKind" ON "EntityApproval" USING btree ("TenantRegistryId", "EntityApprovalKindId", "EntityId", "EntityVersion");
```

## EntityApproval relationships

The EntityApproval table joins to these tables:

```text
"EntityApproval"."ImportId" = "Import"."Id" (by name, many to zero or one)
"EntityApproval"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the EntityApproval table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityApproval {
        int Id PK
        int TenantRegistryId FK
        int ImportId
    }
    Import {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    EntityApproval }o..o| Import : "ImportId = Id, by name"
    EntityApproval }o--o| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityApproval code

The EntityApproval table is mapped by the class `Jube.Data.Poco.EntityApproval` in `Jube.Data/Poco/EntityApproval.cs`.
