---
layout: default
title: LocalCacheInstanceKey
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# LocalCacheInstanceKey

Per key statistics for one local cache: requests, misses, the cost of going remote on a miss, and the subscription and removal activity behind keeping it coherent.

The LocalCacheInstanceKey table is in the Cache area of the database schema and has 14 columns.

Dynamic SQL may not read the LocalCacheInstanceKey table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## LocalCacheInstanceKey columns

```sql
CREATE TABLE "LocalCacheInstanceKey" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "LocalCacheInstanceId" integer,
    "Key" text,
    "CreatedDate" timestamp without time zone,
    "Requests" bigint,
    "Misses" integer,
    "MissRemoteResponseTime" bigint,
    "UnpackResponseTime" bigint,
    "HashSetSubscriptions" integer,
    "HashRemove" integer,
    "HashRemoveMiss" integer,
    "HashRemoveSubscription" integer,
    "HashRemoveSubscriptionMiss" integer,
    "DualMiss" integer,
    CONSTRAINT "PK_LocalCacheInstanceKey" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_LocalCacheInstanceKey_LocalCacheInstanceId_LocalCacheInstanc" FOREIGN KEY ("LocalCacheInstanceId") REFERENCES "LocalCacheInstance" ("Id")
);
COMMENT ON TABLE "LocalCacheInstanceKey" IS 'Per key statistics for one local cache: requests, misses, the cost of going remote on a miss, and the subscription and removal activity behind keeping it coherent.';
```

## LocalCacheInstanceKey indexes

```sql
CREATE INDEX "IX_LocalCacheInstanceKey_CreatedDate" ON "LocalCacheInstanceKey" USING btree ("CreatedDate");
CREATE INDEX "IX_LocalCacheInstanceKey_LocalCacheInstanceId" ON "LocalCacheInstanceKey" USING btree ("LocalCacheInstanceId");
```

## LocalCacheInstanceKey relationships

The LocalCacheInstanceKey table joins to these tables:

```text
"LocalCacheInstanceKey"."LocalCacheInstanceId" = "LocalCacheInstance"."Id" (declared, many to zero or one, "LocalCacheInstanceKey" not readable by dynamic SQL, "LocalCacheInstance" not readable by dynamic SQL)
```

The diagram of the LocalCacheInstanceKey table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    LocalCacheInstance["LocalCacheInstance (not readable by dynamic SQL)"] {
        int Id PK
    }
    LocalCacheInstanceKey["LocalCacheInstanceKey (not readable by dynamic SQL)"] {
        int Id PK
        int LocalCacheInstanceId FK
    }
    LocalCacheInstanceKey }o--o| LocalCacheInstance : "LocalCacheInstanceId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "LocalCacheInstance", "LocalCacheInstanceKey". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## LocalCacheInstanceKey code

The LocalCacheInstanceKey table is mapped by the class `Jube.Data.Poco.LocalCacheInstanceKey` in `Jube.Data/Poco/LocalCacheInstanceKey.cs`.
