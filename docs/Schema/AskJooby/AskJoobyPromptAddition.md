---
layout: default
title: AskJoobyPromptAddition
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyPromptAddition

A piece of standing guidance a tenant has added to what Ask Jooby is told, in the tenant's own words. It is appended to a prompt and never replaces or relaxes anything the platform fixes in code: the scope and write safety rules, the guard, the validator and the shape of its verdict, routing, and the JSON a triage must return. Each row is scoped to every agent, to one agent, to the case narrative or to case triage, and is rendered in Id order. Retiring or deleting a row logically deletes nothing physically; a retired row is simply not rendered, and every save is kept in AskJoobyPromptAdditionVersion. A short hash of the rows in force is recorded on every run so a change in behaviour can be traced to a change in guidance.

The AskJoobyPromptAddition table is in the Ask Jooby area of the database schema and has 15 columns.

Dynamic SQL may not read the AskJoobyPromptAddition table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## AskJoobyPromptAddition columns

```sql
CREATE TABLE "AskJoobyPromptAddition" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The stable external identifier of the addition, used by the application and by Ask Jooby tools instead of the Id.
    "TenantRegistryId" integer NOT NULL,
    -- The tenant whose agents are given this addition. An addition never applies to another tenant.
    "Scope" character varying(100) NOT NULL,
    -- Where the addition is rendered: All for every agent, the system name of one agent such as case-analyst for that agent only, Narrative for the case narrative the platform writes, or Triage for the case triage recommendation. A scope the platform does not know is refused when saving.
    "Body" character varying(2000) NOT NULL,
    -- The guidance itself, written as plain prompt text addressed to the model, up to 2000 characters. It is screened for prompt injection and secrets when saved.
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this addition is for and why it was added, up to 500 characters. Shown to administrators and never sent to the model. NULL when the user has not entered one.
    "Active" boolean DEFAULT (true) NOT NULL,
    -- True while the addition is rendered into prompts; false once it has been retired but is kept for the record.
    "Version" integer NOT NULL,
    -- The number of the latest change made to this addition, counting every save, retirement and revert.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" character varying(255),
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the addition exists, 1 once an administrator has deleted it. The application database role has no DELETE grant, so nothing in this table is ever removed physically.
    "DeletedDate" timestamp without time zone,
    -- When the addition was deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who deleted the addition.
    CONSTRAINT "PK_AskJoobyPromptAddition" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyPromptAddition_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AskJoobyPromptAddition" IS 'A piece of standing guidance a tenant has added to what Ask Jooby is told, in the tenant''s own words. It is appended to a prompt and never replaces or relaxes anything the platform fixes in code: the scope and write safety rules, the guard, the validator and the shape of its verdict, routing, and the JSON a triage must return. Each row is scoped to every agent, to one agent, to the case narrative or to case triage, and is rendered in Id order. Retiring or deleting a row logically deletes nothing physically; a retired row is simply not rendered, and every save is kept in AskJoobyPromptAdditionVersion. A short hash of the rows in force is recorded on every run so a change in behaviour can be traced to a change in guidance.';
```

## AskJoobyPromptAddition indexes

```sql
CREATE INDEX "IX_AskJoobyPromptAddition_TenantRegistryId_Scope" ON "AskJoobyPromptAddition" USING btree ("TenantRegistryId", "Scope");
CREATE UNIQUE INDEX "UX_AskJoobyPromptAddition_Guid" ON "AskJoobyPromptAddition" USING btree ("Guid");
```

## AskJoobyPromptAddition relationships

The AskJoobyPromptAddition table joins to these tables:

```text
"AskJoobyPromptAddition"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "AskJoobyPromptAddition" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the AskJoobyPromptAddition table:

```text
"AskJoobyPromptAdditionVersion"."AskJoobyPromptAdditionId" = "AskJoobyPromptAddition"."Id" (declared, many to zero or one, "AskJoobyPromptAdditionVersion" not readable by dynamic SQL, "AskJoobyPromptAddition" not readable by dynamic SQL)
```

The diagram of the AskJoobyPromptAddition table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyPromptAddition["AskJoobyPromptAddition (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId FK
    }
    AskJoobyPromptAdditionVersion["AskJoobyPromptAdditionVersion (not readable by dynamic SQL)"] {
        int AskJoobyPromptAdditionId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyPromptAddition }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    AskJoobyPromptAdditionVersion }o--o| AskJoobyPromptAddition : "AskJoobyPromptAdditionId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "AskJoobyPromptAddition", "AskJoobyPromptAdditionVersion", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyPromptAddition code

The AskJoobyPromptAddition table is mapped by the class `Jube.Data.Poco.AskJoobyPromptAddition` in `Jube.Data/Poco/AskJoobyPromptAddition.cs`.
