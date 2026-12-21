---
layout: default
title: EntityAnalysisModelRequestXpath
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelRequestXpath

One element extracted from the request payload: its name, its datatype, the path it is read from, whether it is a search key, how it is cached and whether it is encrypted at rest. Everything a rule can see from the transaction itself is defined here.

The EntityAnalysisModelRequestXpath table is in the Models area of the database schema and has 38 columns.

Dynamic SQL may read the EntityAnalysisModelRequestXpath table.

## EntityAnalysisModelRequestXpath columns

EntityAnalysisModelRequestXpath: columns 1 to 19 of 38.

```sql
CREATE TABLE "EntityAnalysisModelRequestXpath" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelId" integer,
    "Name" text,
    "DataTypeId" smallint,
    -- Datatype the value extracted from the request payload is treated as, which governs what rules may predicate on it. 1=String, 2=Integer, 3=Float, 4=Date, 5=Boolean, 6=Latitude, 7=Longitude, 8=IP. Latitude and Longitude are Float in effect; IP is String in effect and is looked up for IP intelligence when a Svirfd entry of the model names it.
    "XPath" text,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "SearchKey" smallint,
    -- Whether this field is a search key, meaning values are indexed and cached for lookup by that key. Nullable smallint, not a boolean: 1 is a search key, 0 or NULL is not.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "InheritedId" integer,
    "Version" integer,
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "SearchKeyCache" smallint,
    "SearchKeyCacheInterval" text,
    "SearchKeyCacheValue" integer,
    "ResponsePayload" smallint
    -- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
);
COMMENT ON TABLE "EntityAnalysisModelRequestXpath" IS 'One element extracted from the request payload: its name, its datatype, the path it is read from, whether it is a search key, how it is cached and whether it is encrypted at rest. Everything a rule can see from the transaction itself is defined here.';
```

EntityAnalysisModelRequestXpath: columns 20 to 38 of 38.

```sql
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "SearchKeyCacheTtlInterval" text;
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "SearchKeyCacheTtlValue" integer;
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "PayloadLocationTypeId" smallint;
-- Where in the request the value is taken from. 1=Body, the JSON post body. Shares its numbering with ReferenceDatePayloadLocationTypeId on EntityAnalysisModel.
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "SearchKeyCacheFetchLimit" integer;
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "ReportTable" integer;
-- Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "SearchKeyCacheSample" integer;
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "DefaultValue" text;
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "EnableOverride" smallint;
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "Guid" uuid;
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "ImportId" integer;
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "Cache" smallint;
-- Whether values for this field are cached. Nullable smallint, not a boolean: 1 caches, 0 or NULL does not.
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "CacheIndexId" integer;
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "EncryptionId" smallint;
-- Field level encryption applied before the value is stored and archived. 0=None, 1=Deterministic (equal plaintexts encrypt alike, so the value stays searchable and groupable), 2=Random (not searchable). NULL behaves as 0.
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "SearchKeyTtlInterval" text;
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "SearchKeyTtlIntervalValue" integer;
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "SearchKeyFetchLimit" integer;
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Request X Path is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
```

EntityAnalysisModelRequestXpath: constraints.

```sql
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD CONSTRAINT "PK_EntityAnalysisModelRequestXpath" PRIMARY KEY ("Id");
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD CONSTRAINT "FK_EntityAnalysisModelRequestXpath_EntityAnalysisModelId_Entity" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id");
ALTER TABLE "EntityAnalysisModelRequestXpath" ADD CONSTRAINT "FK_EntityAnalysisModelRequestXpath_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
```

## EntityAnalysisModelRequestXpath indexes

```sql
CREATE UNIQUE INDEX "IX_EntityAnalysisModelRequestXpath_EntityAnalysisModelId_CacheI" ON "EntityAnalysisModelRequestXpath" USING btree ("EntityAnalysisModelId", "CacheIndexId");
CREATE INDEX "IX_EntityAnalysisModelRequestXpath_EntityAnalysisModelId_Delete" ON "EntityAnalysisModelRequestXpath" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE INDEX "IX_EntityAnalysisModelRequestXpath_Guid" ON "EntityAnalysisModelRequestXpath" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelRequestXpath_ImportId" ON "EntityAnalysisModelRequestXpath" USING btree ("ImportId");
```

## EntityAnalysisModelRequestXpath relationships

The EntityAnalysisModelRequestXpath table joins to these tables:

```text
"EntityAnalysisModelRequestXpath"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelRequestXpath"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelRequestXpath table:

```text
"EntityAnalysisModelRequestXpathVersion"."EntityAnalysisModelRequestXpathId" = "EntityAnalysisModelRequestXpath"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelRequestXpath table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelRequestXpath {
        int Id PK
        int EntityAnalysisModelId FK
        int ImportId FK
    }
    EntityAnalysisModelRequestXpathVersion {
        int EntityAnalysisModelRequestXpathId FK
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelRequestXpath }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelRequestXpath }o--o| Import : "ImportId = Id, declared"
    EntityAnalysisModelRequestXpathVersion }o--o| EntityAnalysisModelRequestXpath : "EntityAnalysisModelRequestXpathId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelRequestXpath code

The EntityAnalysisModelRequestXpath table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelRequestXpath` in `Jube.Data/Poco/EntityAnalysisModelRequestXpath.cs`.
