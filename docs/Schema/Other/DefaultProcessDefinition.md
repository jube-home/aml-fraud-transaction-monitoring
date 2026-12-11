---
layout: default
title: DefaultProcessDefinition
parent: Other Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DefaultProcessDefinition

A template of a ready-made BPMN process or DMN decision table the platform ships: the product copy of a ProcessDefinition and of its first approved ProcessDefinitionVersion, copied into a tenant when its administrator provisions the default processes. Global, so it holds no tenant, and written only when the database is migrated. The outputs of the deployment guard are stored with the document because the copy is SQL and the guard is code. A copy into a tenant carries the Guid of its template in ProcessDefinition.DefaultTemplateGuid.

The DefaultProcessDefinition table is in the Other area of the database schema and has 21 columns.

Dynamic SQL may not read the DefaultProcessDefinition table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## DefaultProcessDefinition columns

```sql
CREATE TABLE "DefaultProcessDefinition" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The stable identity of the template, the same on every install: the md5 of the template table name, the kind and the Key as a Guid, written as a literal in the seed.
    "Key" character varying(64) NOT NULL,
    -- The BPMN process id or DMN decision id the copy is known by, which other processes call it by, so it is never suffixed or translated. Also the stem of the localisation resource keys Key.Name and Key.Description.
    "KindId" smallint NOT NULL,
    -- 1 for a BPMN process, 2 for a DMN decision table. See ProcessDefinition.KindId.
    "ProcessTypeId" smallint,
    -- What the process is for. See ProcessDefinition.ProcessTypeId. Null for a process with no type.
    "Name" character varying(100) NOT NULL,
    -- The English name the copy takes in a tenant when no localised name applies. Up to 100 characters.
    "Description" character varying(900) NOT NULL,
    -- The English description of what the process is for. The copy records it after the installer marker in the reason of its approved version. Up to 900 characters, so that with the installer marker it fits the reason column of a version.
    "Content" text NOT NULL,
    -- The BPMN or DMN document itself, as text, exactly as the deployment guard accepted it.
    "ContentHash" character varying(64) NOT NULL,
    -- SHA-256 of Content as lower case hex, as the deployment guard computed it. A copy whose version hash differs from this is out of date and a reset replaces it.
    "GuardVersion" integer NOT NULL,
    -- The version of the deployment guard that accepted the document when the template was written.
    "HistoryTimeToLiveDays" integer,
    -- How many days the engine keeps the history of the instances of a copy, as the guard reported.
    "TopicsJson" text,
    -- JSON array of the external task topics the document uses, as the guard reported.
    "CalledKeysJson" text,
    -- JSON array of the process ids the document calls, as the guard reported. Every one is itself a template.
    "DecisionKeysJson" text,
    -- JSON array of the decision ids the document refers to, as the guard reported. Every one is itself a template.
    "RunAsUser" character varying(255),
    -- The Jube user the service tasks of a copy run as. Null for a decision table and for a process whose service tasks run as the person who started it.
    "SortOrder" integer DEFAULT (0) NOT NULL,
    -- The order the templates are listed and copied in, ascending.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the template row was written by the migration.
    "CreatedUser" character varying(255) NOT NULL,
    -- Always Administrator: templates are product data.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the template is shipped, 1 once it has been withdrawn. A withdrawn template is not copied.
    "DeletedDate" timestamp without time zone,
    -- When the template was withdrawn, in UTC.
    "DeletedUser" character varying(255),
    -- Who withdrew the template.
    CONSTRAINT "PK_DefaultProcessDefinition" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "DefaultProcessDefinition" IS 'A template of a ready-made BPMN process or DMN decision table the platform ships: the product copy of a ProcessDefinition and of its first approved ProcessDefinitionVersion, copied into a tenant when its administrator provisions the default processes. Global, so it holds no tenant, and written only when the database is migrated. The outputs of the deployment guard are stored with the document because the copy is SQL and the guard is code. A copy into a tenant carries the Guid of its template in ProcessDefinition.DefaultTemplateGuid.';
```

## DefaultProcessDefinition indexes

```sql
CREATE UNIQUE INDEX "UX_DefaultProcessDefinition_Guid" ON "DefaultProcessDefinition" USING btree ("Guid");
CREATE UNIQUE INDEX "UX_DefaultProcessDefinition_Kind_Key" ON "DefaultProcessDefinition" USING btree ("KindId", "Key");
```

## DefaultProcessDefinition relationships

The DefaultProcessDefinition table has no declared, mapped or by name relationships.

## DefaultProcessDefinition code

The DefaultProcessDefinition table is mapped by the class `Jube.Data.Poco.DefaultProcessDefinition` in `Jube.Data/Poco/DefaultProcessDefinition.cs`.
