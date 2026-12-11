---
layout: default
title: AskJoobyPromptAdditionVersion
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyPromptAdditionVersion

The append only history of every change made to a prompt addition: one row per save, retirement, deletion and revert, holding the whole addition as it stood after the change, with who made it, when, and the optional note they gave. A revert writes a new row that points at the version it restored. The (addition, version) pair is unique, which is what stops two administrators saving over each other silently.

The AskJoobyPromptAdditionVersion table is in the Ask Jooby area of the database schema and has 17 columns.

Dynamic SQL may not read the AskJoobyPromptAdditionVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## AskJoobyPromptAdditionVersion columns

```sql
CREATE TABLE "AskJoobyPromptAdditionVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyPromptAdditionId" integer,
    -- The live addition row this change was made to.
    "Guid" uuid NOT NULL,
    -- The identifier of the addition, repeated here so the history of one addition can be read without the live row.
    "TenantRegistryId" integer NOT NULL,
    -- The tenant whose agents are given this addition. An addition never applies to another tenant.
    "Scope" character varying(100) NOT NULL,
    -- Where the addition is rendered: All for every agent, the system name of one agent such as case-analyst for that agent only, Narrative for the case narrative the platform writes, or Triage for the case triage recommendation. A scope the platform does not know is refused when saving.
    "Body" character varying(2000),
    -- The guidance as it stood after this change.
    "Description" character varying(500),
    -- The Description the addition carried after this change.
    "Active" boolean DEFAULT (true) NOT NULL,
    -- Whether the addition was in force after this change.
    "Version" integer NOT NULL,
    -- The number of the latest change made to this addition, counting every save, retirement and revert.
    "ActionId" smallint NOT NULL,
    -- 1 save of a new or changed addition, 2 retirement or deletion, 3 revert to the content of an earlier version.
    "RevertedFromVersion" integer,
    -- For a revert, the version number whose content was restored. Null for any other action.
    "ChangeNote" character varying(500),
    -- The reason the administrator gave for the change, up to 500 characters. Optional.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 always for a history row. The column exists for conformity with the rest of the schema; history is never deleted.
    "DeletedDate" timestamp without time zone,
    -- When the addition was deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who deleted the addition.
    CONSTRAINT "PK_AskJoobyPromptAdditionVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyPromptAdditionVersion_AskJoobyPromptAdditionId_AskJo" FOREIGN KEY ("AskJoobyPromptAdditionId") REFERENCES "AskJoobyPromptAddition" ("Id"),
    CONSTRAINT "FK_AskJoobyPromptAdditionVersion_TenantRegistryId_TenantRegistr" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AskJoobyPromptAdditionVersion" IS 'The append only history of every change made to a prompt addition: one row per save, retirement, deletion and revert, holding the whole addition as it stood after the change, with who made it, when, and the optional note they gave. A revert writes a new row that points at the version it restored. The (addition, version) pair is unique, which is what stops two administrators saving over each other silently.';
```

## AskJoobyPromptAdditionVersion indexes

```sql
CREATE INDEX "IX_AskJoobyPromptAdditionVersion_AskJoobyPromptAdditionId_Versi" ON "AskJoobyPromptAdditionVersion" USING btree ("AskJoobyPromptAdditionId", "Version" DESC);
CREATE INDEX "IX_AskJoobyPromptAdditionVersion_TenantRegistryId" ON "AskJoobyPromptAdditionVersion" USING btree ("TenantRegistryId");
CREATE UNIQUE INDEX "UX_AskJoobyPromptAdditionVersion_Guid_Version" ON "AskJoobyPromptAdditionVersion" USING btree ("Guid", "Version");
```

## AskJoobyPromptAdditionVersion relationships

The AskJoobyPromptAdditionVersion table joins to these tables:

```text
"AskJoobyPromptAdditionVersion"."AskJoobyPromptAdditionId" = "AskJoobyPromptAddition"."Id" (declared, many to zero or one, "AskJoobyPromptAdditionVersion" not readable by dynamic SQL, "AskJoobyPromptAddition" not readable by dynamic SQL)
"AskJoobyPromptAdditionVersion"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "AskJoobyPromptAdditionVersion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AskJoobyPromptAdditionVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyPromptAddition["AskJoobyPromptAddition (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyPromptAdditionVersion["AskJoobyPromptAdditionVersion (not readable by dynamic SQL)"] {
        int Id PK
        int AskJoobyPromptAdditionId FK
        int TenantRegistryId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyPromptAdditionVersion }o--o| AskJoobyPromptAddition : "AskJoobyPromptAdditionId = Id, declared, not readable by dynamic SQL"
    AskJoobyPromptAdditionVersion }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "AskJoobyPromptAddition", "AskJoobyPromptAdditionVersion", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyPromptAdditionVersion code

The AskJoobyPromptAdditionVersion table is mapped by the class `Jube.Data.Poco.AskJoobyPromptAdditionVersion` in `Jube.Data/Poco/AskJoobyPromptAdditionVersion.cs`.
