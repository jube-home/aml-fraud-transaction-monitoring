---
layout: default
title: ArchiveKeyVersion
parent: Archive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ArchiveKeyVersion

Superseded ArchiveKey rows, kept when an entry is replaced, for instance by reprocessing. The live projection is in ArchiveKey.

The ArchiveKeyVersion table is in the Archive area of the database schema and has 13 columns.

Dynamic SQL may read the ArchiveKeyVersion table.

## ArchiveKeyVersion columns

```sql
CREATE TABLE "ArchiveKeyVersion" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ArchiveKeyId" bigint,
    "ProcessingTypeId" smallint,
    -- Which stage of model invocation produced the archived key, written only for elements marked for the report table. 1=request payload field, whether extracted by XPath or reflected off an inline script; 3=inline function; 5=abstraction rule, and also a TTL counter defaulted to zero; 6=abstraction calculation; 9=HTTP adaptation; 11=activation rule. This is NOT the same enumeration as ExhaustiveSearchInstanceVariable.ProcessingTypeId, which numbers the same concepts differently.
    "Key" text,
    "KeyValueString" text,
    "KeyValueInteger" integer,
    "KeyValueFloat" double precision,
    "KeyValueBoolean" smallint,
    "KeyValueDate" timestamp without time zone,
    "KeyValueLong" bigint,
    "EntityAnalysisModelInstanceEntryGuid" uuid NOT NULL,
    "Version" integer,
    "EntityAnalysisModelsReprocessingRuleInstanceId" integer,
    CONSTRAINT "PK_ArchiveKeyVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ArchiveKeyVersion_ArchiveKeyId_ArchiveKey_Id" FOREIGN KEY ("ArchiveKeyId") REFERENCES "ArchiveKey" ("Id")
);
COMMENT ON TABLE "ArchiveKeyVersion" IS 'Superseded ArchiveKey rows, kept when an entry is replaced, for instance by reprocessing. The live projection is in ArchiveKey.';
```

## ArchiveKeyVersion indexes

```sql
CREATE INDEX "IX_ArchiveKeyVersion_ArchiveKeyId" ON "ArchiveKeyVersion" USING btree ("ArchiveKeyId");
CREATE INDEX "IX_ArchiveKeyVersion_EntityAnalysisModelInstanceEntryGuid_Key_P" ON "ArchiveKeyVersion" USING btree ("EntityAnalysisModelInstanceEntryGuid", "Key", "ProcessingTypeId");
```

## ArchiveKeyVersion relationships

The ArchiveKeyVersion table joins to these tables:

```text
"ArchiveKeyVersion"."ArchiveKeyId" = "ArchiveKey"."Id" (declared, many to zero or one)
```

The diagram of the ArchiveKeyVersion table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ArchiveKey {
        bigint Id PK
    }
    ArchiveKeyVersion {
        bigint Id PK
        bigint ArchiveKeyId FK
    }
    ArchiveKeyVersion }o--o| ArchiveKey : "ArchiveKeyId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ArchiveKeyVersion code

The ArchiveKeyVersion table is mapped by the class `Jube.Data.Poco.ArchiveKeyVersion` in `Jube.Data/Poco/ArchiveKeyVersion.cs`.
