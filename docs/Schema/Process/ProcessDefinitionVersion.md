---
layout: default
title: ProcessDefinitionVersion
parent: Process Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ProcessDefinitionVersion

One uploaded revision of a definition and where it stands in maker-checker approval. Only a version that passed the deployment guard can be stored, and only an approved version is deployed to the engine. Approval covers the authority too: RunAsUser is the service account the process's service tasks act as, and RequiredPermissions are the permissions a user must hold to start it.

The ProcessDefinitionVersion table is in the Process area of the database schema and has 28 columns.

Dynamic SQL may not read the ProcessDefinitionVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ProcessDefinitionVersion columns

ProcessDefinitionVersion: columns 1 to 14 of 28.

```sql
CREATE TABLE "ProcessDefinitionVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ProcessDefinitionId" integer NOT NULL,
    -- The definition the version belongs to, matching ProcessDefinition.Id.
    "VersionNumber" integer NOT NULL,
    -- The version number within the definition, starting at 1.
    "StatusId" smallint NOT NULL,
    -- Enumeration (ProcessDefinitionVersionStatus): 1 draft, 2 pending approval, 3 approved and deployed, 4 rejected, 5 retired when its definition was deleted, 6 superseded by a later approved version, 7 suspended because the stored document no longer passes the deployment guard or no longer matches the hash recorded at upload. A draft or rejected version can be replaced by uploading again; an approved version is never edited.
    "Content" text NOT NULL,
    -- The BPMN or DMN document itself, as text.
    "ContentHash" character varying(64) NOT NULL,
    -- SHA-256 of Content as lower case hex. Approval and deployment re-inspect the stored bytes with the guard and refuse to continue unless the hash is unchanged, so the bytes approved are the bytes deployed.
    "GuardVersion" integer NOT NULL,
    -- The version of the deployment guard that accepted this document at upload. Approval re-runs the current guard, so a document accepted by an older guard that the current one refuses cannot be approved.
    "HistoryTimeToLiveDays" integer,
    -- How many days the engine keeps the history of the instances of this version.
    "TopicsJson" text,
    -- JSON array of the external task topics the document uses, as reported by the guard.
    "CalledKeysJson" text,
    -- JSON array of the process ids the document calls, as reported by the guard.
    "DecisionKeysJson" text,
    -- JSON array of the decision ids the document refers to, as reported by the guard.
    "RunAsUser" character varying(255),
    -- The Jube user the process's service tasks run as, fixed at submission and covered by approval. Null for a decision table.
    "RequiredPermissionsJson" text,
    -- JSON array of PermissionSpecification ids a user must hold all of to start the process or see its instances, in the same way an agent definition lists the permissions it requires.
    "SubmittedUser" character varying(255)
    -- The user who submitted the version for approval.
);
COMMENT ON TABLE "ProcessDefinitionVersion" IS 'One uploaded revision of a definition and where it stands in maker-checker approval. Only a version that passed the deployment guard can be stored, and only an approved version is deployed to the engine. Approval covers the authority too: RunAsUser is the service account the process''s service tasks act as, and RequiredPermissions are the permissions a user must hold to start it.';
```

ProcessDefinitionVersion: columns 15 to 28 of 28.

```sql
ALTER TABLE "ProcessDefinitionVersion" ADD COLUMN "SubmittedDate" timestamp without time zone;
-- When the version was submitted for approval (UTC).
ALTER TABLE "ProcessDefinitionVersion" ADD COLUMN "DecidedUser" character varying(255);
-- The user who approved or rejected the version.
ALTER TABLE "ProcessDefinitionVersion" ADD COLUMN "DecidedDate" timestamp without time zone;
-- When the version was approved or rejected (UTC). Null while it is undecided.
ALTER TABLE "ProcessDefinitionVersion" ADD COLUMN "DecisionReason" character varying(1000);
-- The reason given for a rejection.
ALTER TABLE "ProcessDefinitionVersion" ADD COLUMN "DeploymentId" character varying(100);
-- The engine's id for the deployment made when the version was approved. Null until deployed.
ALTER TABLE "ProcessDefinitionVersion" ADD COLUMN "EngineDefinitionId" character varying(255);
-- The id the process engine gave the deployed definition. Null until deployed.
ALTER TABLE "ProcessDefinitionVersion" ADD COLUMN "DeployedDate" timestamp without time zone;
-- When the version was deployed to the engine (UTC). Null until deployed.
ALTER TABLE "ProcessDefinitionVersion" ADD COLUMN "RetiredDate" timestamp without time zone;
-- When the version was retired because its definition was deleted (UTC). Null for a version that has not been retired.
ALTER TABLE "ProcessDefinitionVersion" ADD COLUMN "CreatedDate" timestamp without time zone;
ALTER TABLE "ProcessDefinitionVersion" ADD COLUMN "CreatedUser" character varying(255);
ALTER TABLE "ProcessDefinitionVersion" ADD COLUMN "Deleted" smallint DEFAULT (0) NOT NULL;
-- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
ALTER TABLE "ProcessDefinitionVersion" ADD COLUMN "DeletedDate" timestamp without time zone;
-- When the row was logically deleted, in UTC.
ALTER TABLE "ProcessDefinitionVersion" ADD COLUMN "DeletedUser" character varying(255);
-- The user who logically deleted the row, or the user who ran the Preservation import that cleared it.
ALTER TABLE "ProcessDefinitionVersion" ADD COLUMN "ImportId" integer;
-- The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
```

ProcessDefinitionVersion: constraints.

```sql
ALTER TABLE "ProcessDefinitionVersion" ADD CONSTRAINT "PK_ProcessDefinitionVersion" PRIMARY KEY ("Id");
ALTER TABLE "ProcessDefinitionVersion" ADD CONSTRAINT "FK_ProcessDefinitionVersion_ProcessDefinitionId_ProcessDefiniti" FOREIGN KEY ("ProcessDefinitionId") REFERENCES "ProcessDefinition" ("Id");
```

## ProcessDefinitionVersion indexes

```sql
CREATE INDEX "IX_ProcessDefinitionVersion_StatusId" ON "ProcessDefinitionVersion" USING btree ("StatusId");
CREATE UNIQUE INDEX "UX_ProcessDefinitionVersion_Definition_Number" ON "ProcessDefinitionVersion" USING btree ("ProcessDefinitionId", "VersionNumber") WHERE "Deleted" = 0;
```

## ProcessDefinitionVersion relationships

The ProcessDefinitionVersion table joins to these tables:

```text
"ProcessDefinitionVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "ProcessDefinitionVersion" not readable by dynamic SQL)
"ProcessDefinitionVersion"."ProcessDefinitionId" = "ProcessDefinition"."Id" (declared, many to one, "ProcessDefinitionVersion" not readable by dynamic SQL, "ProcessDefinition" not readable by dynamic SQL)
```

These tables join to the ProcessDefinitionVersion table:

```text
"ProcessInstance"."DefinitionVersionId" = "ProcessDefinitionVersion"."Id" (declared, many to one, "ProcessInstance" not readable by dynamic SQL, "ProcessDefinitionVersion" not readable by dynamic SQL)
```

The diagram of the ProcessDefinitionVersion table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Import {
        int Id PK
    }
    ProcessDefinition["ProcessDefinition (not readable by dynamic SQL)"] {
        int Id PK
    }
    ProcessDefinitionVersion["ProcessDefinitionVersion (not readable by dynamic SQL)"] {
        int Id PK
        int ProcessDefinitionId FK
        int ImportId
    }
    ProcessInstance["ProcessInstance (not readable by dynamic SQL)"] {
        int DefinitionVersionId FK
    }
    ProcessDefinitionVersion }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    ProcessDefinitionVersion }o--|| ProcessDefinition : "ProcessDefinitionId = Id, declared, not readable by dynamic SQL"
    ProcessInstance }o--|| ProcessDefinitionVersion : "DefinitionVersionId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ProcessDefinition", "ProcessDefinitionVersion", "ProcessInstance". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ProcessDefinitionVersion code

The ProcessDefinitionVersion table is mapped by the class `Jube.Data.Poco.ProcessDefinitionVersion` in `Jube.Data/Poco/ProcessDefinitionVersion.cs`.
