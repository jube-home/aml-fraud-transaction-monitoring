---
layout: default
title: ModelInvokeWarning
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ModelInvokeWarning

One row per invocation that ran slower than its warning threshold, with the elapsed time, the gap since the previous entry and the thread it ran on. Written only on breach.

The ModelInvokeWarning table is in the Models area of the database schema and has 11 columns.

Dynamic SQL may not read the ModelInvokeWarning table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ModelInvokeWarning columns

```sql
CREATE TABLE "ModelInvokeWarning" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "EntityAnalysisModelGuid" uuid,
    "EntityAnalysisModelName" character varying(255),
    "EntityAnalysisModelInstanceEntryGuid" uuid,
    "Message" text,
    "ElapsedMicroseconds" bigint,
    "SinceLastEntryMicroseconds" bigint,
    "ThreadId" integer,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_ModelInvokeWarning" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ModelInvokeWarning" IS 'One row per invocation that ran slower than its warning threshold, with the elapsed time, the gap since the previous entry and the thread it ran on. Written only on breach.';
```

## ModelInvokeWarning indexes

```sql
CREATE INDEX "IX_ModelInvokeWarning_CreatedDate" ON "ModelInvokeWarning" USING btree ("CreatedDate");
CREATE INDEX "IX_ModelInvokeWarning_EntityAnalysisModelGuid" ON "ModelInvokeWarning" USING btree ("EntityAnalysisModelGuid");
CREATE INDEX "IX_ModelInvokeWarning_EntityAnalysisModelName_Trgm" ON "ModelInvokeWarning" USING gin ((lower("EntityAnalysisModelName")) gin_trgm_ops);
CREATE INDEX "IX_ModelInvokeWarning_Message_Trgm" ON "ModelInvokeWarning" USING gin ((lower("Message")) gin_trgm_ops);
CREATE INDEX "IX_ModelInvokeWarning_OccurredDate" ON "ModelInvokeWarning" USING btree ("OccurredDate");
```

## ModelInvokeWarning relationships

The ModelInvokeWarning table has no declared, mapped or by name relationships.

## ModelInvokeWarning code

The ModelInvokeWarning table is mapped by the class `Jube.Data.Poco.ModelInvokeWarning` in `Jube.Data/Poco/ModelInvokeWarning.cs`.
