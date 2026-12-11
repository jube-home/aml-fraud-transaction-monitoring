---
layout: default
title: EntityAnalysisModelRequestXpathVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelRequestXpathVersion

Audit history for EntityAnalysisModelRequestXpath. On update the superseded EntityAnalysisModelRequestXpath row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelRequestXpathId points back at the live row. See EntityAnalysisModelRequestXpath for what the columns mean.

The EntityAnalysisModelRequestXpathVersion table is in the Models area of the database schema and has 38 columns.

Dynamic SQL may read the EntityAnalysisModelRequestXpathVersion table.

## EntityAnalysisModelRequestXpathVersion columns

EntityAnalysisModelRequestXpathVersion: columns 1 to 19 of 38.

```sql
CREATE TABLE "EntityAnalysisModelRequestXpathVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelRequestXpathId" integer,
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
    "SearchKeyCacheValue" integer
);
COMMENT ON TABLE "EntityAnalysisModelRequestXpathVersion" IS 'Audit history for EntityAnalysisModelRequestXpath. On update the superseded EntityAnalysisModelRequestXpath row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelRequestXpathId points back at the live row. See EntityAnalysisModelRequestXpath for what the columns mean.';
```

EntityAnalysisModelRequestXpathVersion: columns 20 to 38 of 38.

```sql
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "ResponsePayload" smallint;
-- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "SearchKeyCacheTtlInterval" text;
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "SearchKeyCacheTtlValue" integer;
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "PayloadLocationTypeId" smallint;
-- Where in the request the value is taken from. 1=Body, the JSON post body. Shares its numbering with ReferenceDatePayloadLocationTypeId on EntityAnalysisModel.
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "SearchKeyCacheFetchLimit" integer;
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "ReportTable" integer;
-- Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "SearchKeyCacheSample" integer;
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "DefaultValue" text;
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "EnableOverride" smallint;
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "Guid" uuid;
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "SearchKeyTtlInterval" text;
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "SearchKeyTtlIntervalValue" text;
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "SearchKeyFetchLimit" integer;
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "Cache" smallint;
-- Whether values for this field are cached. Nullable smallint, not a boolean: 1 caches, 0 or NULL does not.
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "CacheIndexId" integer;
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "EncryptionId" smallint;
-- Field level encryption applied before the value is stored and archived. 0=None, 1=Deterministic (equal plaintexts encrypt alike, so the value stays searchable and groupable), 2=Random (not searchable). NULL behaves as 0.
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD COLUMN "Description" character varying(500);
-- The Description the Request X Path carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelRequestXpath.
```

EntityAnalysisModelRequestXpathVersion: constraints.

```sql
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD CONSTRAINT "PK_EntityAnalysisModelRequestXpathVersion" PRIMARY KEY ("Id");
ALTER TABLE "EntityAnalysisModelRequestXpathVersion" ADD CONSTRAINT "FK_EntityAnalysisModelRequestXpathVersion_EntityAnalysisModelRe" FOREIGN KEY ("EntityAnalysisModelRequestXpathId") REFERENCES "EntityAnalysisModelRequestXpath" ("Id");
```

## EntityAnalysisModelRequestXpathVersion indexes

The EntityAnalysisModelRequestXpathVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelRequestXpathVersion relationships

The EntityAnalysisModelRequestXpathVersion table joins to these tables:

```text
"EntityAnalysisModelRequestXpathVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelRequestXpathVersion"."EntityAnalysisModelRequestXpathId" = "EntityAnalysisModelRequestXpath"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelRequestXpathVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelRequestXpath {
        int Id PK
    }
    EntityAnalysisModelRequestXpathVersion {
        int Id PK
        int EntityAnalysisModelRequestXpathId FK
        int EntityAnalysisModelId
    }
    EntityAnalysisModelRequestXpathVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name"
    EntityAnalysisModelRequestXpathVersion }o--o| EntityAnalysisModelRequestXpath : "EntityAnalysisModelRequestXpathId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelRequestXpathVersion code

The EntityAnalysisModelRequestXpathVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelRequestXpathVersion` in `Jube.Data/Poco/EntityAnalysisModelRequestXpathVersion.cs`.
