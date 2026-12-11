---
layout: default
title: LocalCacheInstanceLru
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# LocalCacheInstanceLru

Periodic samples of a local cache's least recently used accounting: what was requested, added, removed, evicted and updated, in both bytes and count.

The LocalCacheInstanceLru table is in the Cache area of the database schema and has 15 columns.

Dynamic SQL may not read the LocalCacheInstanceLru table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## LocalCacheInstanceLru columns

```sql
CREATE TABLE "LocalCacheInstanceLru" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "LocalCacheInstanceId" integer,
    "CreatedDate" timestamp without time zone,
    "Bytes" bigint,
    "Count" bigint,
    "RequestBytes" bigint,
    "RequestCount" bigint,
    "AddBytes" bigint,
    "AddCount" bigint,
    "RemoveBytes" bigint,
    "RemoveCount" bigint,
    "EvictionBytes" bigint,
    "EvictionCount" bigint,
    "UpdateBytes" bigint,
    "UpdateCount" bigint,
    CONSTRAINT "PK_LocalCacheInstanceLru" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_LocalCacheInstanceLru_LocalCacheInstanceId_LocalCacheInstanc" FOREIGN KEY ("LocalCacheInstanceId") REFERENCES "LocalCacheInstance" ("Id")
);
COMMENT ON TABLE "LocalCacheInstanceLru" IS 'Periodic samples of a local cache''s least recently used accounting: what was requested, added, removed, evicted and updated, in both bytes and count.';
```

## LocalCacheInstanceLru indexes

```sql
CREATE INDEX "IX_LocalCacheInstanceLru_CreatedDate" ON "LocalCacheInstanceLru" USING btree ("CreatedDate");
CREATE INDEX "IX_LocalCacheInstanceLru_LocalCacheInstanceId" ON "LocalCacheInstanceLru" USING btree ("LocalCacheInstanceId");
```

## LocalCacheInstanceLru relationships

The LocalCacheInstanceLru table joins to these tables:

```text
"LocalCacheInstanceLru"."LocalCacheInstanceId" = "LocalCacheInstance"."Id" (declared, many to zero or one, "LocalCacheInstanceLru" not readable by dynamic SQL, "LocalCacheInstance" not readable by dynamic SQL)
```

The diagram of the LocalCacheInstanceLru table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    LocalCacheInstance["LocalCacheInstance (not readable by dynamic SQL)"] {
        int Id PK
    }
    LocalCacheInstanceLru["LocalCacheInstanceLru (not readable by dynamic SQL)"] {
        int Id PK
        int LocalCacheInstanceId FK
    }
    LocalCacheInstanceLru }o--o| LocalCacheInstance : "LocalCacheInstanceId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "LocalCacheInstance", "LocalCacheInstanceLru". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## LocalCacheInstanceLru code

The LocalCacheInstanceLru table is mapped by the class `Jube.Data.Poco.LocalCacheInstanceLru` in `Jube.Data/Poco/LocalCacheInstanceLru.cs`.
