---
layout: default
title: LocalCacheInstance
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# LocalCacheInstance

The in process local cache held by one engine instance, with how it filled at startup and its current size against the managed heap.

The LocalCacheInstance table is in the Cache area of the database schema and has 15 columns.

Dynamic SQL may not read the LocalCacheInstance table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## LocalCacheInstance columns

```sql
CREATE TABLE "LocalCacheInstance" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Instance" text,
    "Guid" uuid,
    "CreatedDate" timestamp without time zone,
    "Fill" smallint,
    "FillStartedDate" timestamp without time zone,
    "FillCount" bigint,
    "FillBytes" bigint,
    "Filled" smallint,
    "FillEndedDate" timestamp without time zone,
    "Bytes" bigint,
    "Count" bigint,
    "HeapSizeBytes" bigint,
    "TotalCommittedBytes" bigint,
    "UpdatedDate" timestamp without time zone,
    CONSTRAINT "PK_LocalCacheInstance" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "LocalCacheInstance" IS 'The in process local cache held by one engine instance, with how it filled at startup and its current size against the managed heap.';
```

## LocalCacheInstance indexes

The LocalCacheInstance table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## LocalCacheInstance relationships

These tables join to the LocalCacheInstance table:

```text
"LocalCacheInstanceKey"."LocalCacheInstanceId" = "LocalCacheInstance"."Id" (declared, many to zero or one, "LocalCacheInstanceKey" not readable by dynamic SQL, "LocalCacheInstance" not readable by dynamic SQL)
"LocalCacheInstanceLru"."LocalCacheInstanceId" = "LocalCacheInstance"."Id" (declared, many to zero or one, "LocalCacheInstanceLru" not readable by dynamic SQL, "LocalCacheInstance" not readable by dynamic SQL)
```

The diagram of the LocalCacheInstance table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    LocalCacheInstance["LocalCacheInstance (not readable by dynamic SQL)"] {
        int Id PK
    }
    LocalCacheInstanceKey["LocalCacheInstanceKey (not readable by dynamic SQL)"] {
        int LocalCacheInstanceId FK
    }
    LocalCacheInstanceLru["LocalCacheInstanceLru (not readable by dynamic SQL)"] {
        int LocalCacheInstanceId FK
    }
    LocalCacheInstanceKey }o--o| LocalCacheInstance : "LocalCacheInstanceId = Id, declared, not readable by dynamic SQL"
    LocalCacheInstanceLru }o--o| LocalCacheInstance : "LocalCacheInstanceId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "LocalCacheInstance", "LocalCacheInstanceKey", "LocalCacheInstanceLru". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## LocalCacheInstance code

The LocalCacheInstance table is mapped by the class `Jube.Data.Poco.LocalCacheInstance` in `Jube.Data/Poco/LocalCacheInstance.cs`.
